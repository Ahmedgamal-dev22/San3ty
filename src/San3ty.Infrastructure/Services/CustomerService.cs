using AutoMapper;
using Microsoft.EntityFrameworkCore;
using San3ty.Application.Common;
using San3ty.Application.Interfaces.Customer;
using San3ty.Application.Interfaces.Payments;
using San3ty.Application.Interfaces.Repositories;
using San3ty.Application.ViewModels.Customer;
using San3ty.Domain.Entities.Models;
using San3ty.Domain.Enums;
using San3ty.Infrastructure.Data;
using San3ty.Infrastructure.Repositories;

namespace San3ty.Infrastructure.Services;

/// <summary>
/// Infrastructure implementation of the Customer Module services.
/// Adheres strictly to Clean Architecture, ISP, and full transaction safety.
/// Integrates Repositories for Domain Model operations (PDF Chapter 3).
/// </summary>
public class CustomerService :
    ICustomerCatalogService,
    ICustomerBookingService,
    ICustomerInvoiceService,
    ICustomerSupportService,
    ICustomerProfileService,
    ICustomerMockService
{
    private readonly AppDbContext context;
    private readonly IMapper mapper;
    private readonly IBookingRepository bookingRepository;
    private readonly IInvoiceRepository invoiceRepository;
    private readonly ITechnicianRepository technicianRepository;
    private readonly IUserRepository userRepository;
    private readonly IStripePaymentService? stripePaymentService;

    public CustomerService(AppDbContext context, IMapper mapper)
        : this(context, mapper, null, null, null, null, null)
    {
    }

    public CustomerService(
        AppDbContext context,
        IMapper mapper,
        IBookingRepository? bookingRepository = null,
        IInvoiceRepository? invoiceRepository = null,
        ITechnicianRepository? technicianRepository = null,
        IUserRepository? userRepository = null,
        IStripePaymentService? stripePaymentService = null)
    {
        this.context = context;
        this.mapper = mapper;
        this.bookingRepository = bookingRepository ?? new BookingRepository(context);
        this.invoiceRepository = invoiceRepository ?? new InvoiceRepository(context);
        this.technicianRepository = technicianRepository ?? new TechnicianRepository(context);
        this.userRepository = userRepository ?? new UserRepository(context);
        this.stripePaymentService = stripePaymentService;
    }
    // =========================================================================
    // 1. Catalog & Search Service
    // =========================================================================
    public async Task<CustomerHomeViewModel> GetHomeCatalogAsync()
    {
        var services = await context.Services
            .AsNoTracking()
            .Include(s => s.Technicians)
            .Where(s => s.IsActive)
            .OrderBy(s => s.Id)
            .ToListAsync();

        var topTechs = await context.Technicians
            .AsNoTracking()
            .Include(t => t.Service)
            .Include(t => t.ServiceAreas)
            .Where(t => t.VerificationStatus == VerificationStatus.Verified && t.AccountStatus == AccountStatus.Active)
            .OrderByDescending(t => t.AverageRating)
            .Take(4)
            .ToListAsync();

        var activeTechCount = await context.Technicians
            .CountAsync(t => t.VerificationStatus == VerificationStatus.Verified && t.AccountStatus == AccountStatus.Active);

        var completedCount = await context.Bookings
            .CountAsync(b => b.Status == BookingStatus.Completed);

        return new CustomerHomeViewModel
        {
            Categories = mapper.Map<List<ServiceCardViewModel>>(services),
            TopRatedTechnicians = mapper.Map<List<FeaturedTechnicianViewModel>>(topTechs),
            ActiveTechniciansCount = activeTechCount,
            CompletedServicesCount = completedCount,
            WarrantyDaysGuaranteed = 7m
        };
    }

    public async Task<TechnicianSearchFilterViewModel> SearchTechniciansAsync(
        string? specialty,
        string? governorate,
        string? district,
        decimal? maxFee,
        decimal? minRating,
        bool availableTodayOnly,
        string? searchQuery,
        string? sortBy = null,
        int pageNumber = 1,
        int pageSize = 9)
    {
        var allServices = await context.Services
            .AsNoTracking()
            .Include(s => s.Technicians)
            .Where(s => s.IsActive)
            .ToListAsync();

        var availableGovernorates = await context.ServiceAreas
            .AsNoTracking()
            .Select(a => a.Governorate)
            .Where(g => !string.IsNullOrEmpty(g))
            .Distinct()
            .OrderBy(g => g)
            .ToListAsync();

        if (!availableGovernorates.Any())
        {
            availableGovernorates = ["القاهرة", "الجيزة", "الإسكندرية", "القليوبية"];
        }

        var query = context.Technicians
            .AsNoTracking()
            .Include(t => t.Service)
            .Include(t => t.ServiceAreas)
            .Include(t => t.AvailabilitySlots)
            .Include(t => t.Reviews)
            .Where(t => t.VerificationStatus == VerificationStatus.Verified && t.AccountStatus == AccountStatus.Active)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(specialty))
        {
            query = query.Where(t => t.Service != null && (t.Service.NameEn == specialty || t.Service.NameAr == specialty));
        }

        if (!string.IsNullOrWhiteSpace(governorate))
        {
            query = query.Where(t => t.ServiceAreas.Any(a => a.Governorate == governorate));
        }

        if (!string.IsNullOrWhiteSpace(district))
        {
            query = query.Where(t => t.ServiceAreas.Any(a => a.District == district));
        }

        if (maxFee.HasValue && maxFee.Value > 0)
        {
            query = query.Where(t => t.Service != null && t.Service.InspectionFee <= maxFee.Value);
        }

        if (minRating.HasValue && minRating.Value > 0)
        {
            query = query.Where(t => t.AverageRating >= minRating.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            var s = searchQuery.Trim().ToLower();
            query = query.Where(t => t.FullName.ToLower().Contains(s) || (t.Service != null && t.Service.NameAr.Contains(s)));
        }

        var list = await query.ToListAsync();

        if (availableTodayOnly)
        {
            var today = DateTime.UtcNow.Date;
            list = list.Where(t => t.AvailabilitySlots.Any(slot => slot.StartTime.Date == today && slot.SlotType == SlotType.Available && !slot.IsLocked)).ToList();
        }

        // Apply Sorting
        list = sortBy switch
        {
            "fee_asc" => list.OrderBy(t => t.Service?.InspectionFee ?? 0).ThenByDescending(t => t.AverageRating).ToList(),
            "fee_desc" => list.OrderByDescending(t => t.Service?.InspectionFee ?? 0).ThenByDescending(t => t.AverageRating).ToList(),
            "exp_desc" => list.OrderByDescending(t => t.YearsOfExperience).ThenByDescending(t => t.AverageRating).ToList(),
            _ => list.OrderByDescending(t => t.AverageRating).ThenByDescending(t => t.Reviews.Count).ToList()
        };

        var totalCount = list.Count;
        if (pageNumber < 1) pageNumber = 1;
        if (pageSize < 1) pageSize = 9;

        var pagedList = list.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList();

        return new TechnicianSearchFilterViewModel
        {
            SelectedSpecialty = specialty,
            SelectedGovernorate = governorate,
            SelectedDistrict = district,
            MaxInspectionFee = maxFee,
            MinRating = minRating,
            AvailableTodayOnly = availableTodayOnly,
            SearchQuery = searchQuery,
            SortBy = sortBy ?? "rating_desc",
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount,
            AvailableGovernorates = availableGovernorates,
            AvailableServices = mapper.Map<List<ServiceCardViewModel>>(allServices),
            Results = mapper.Map<List<TechnicianSearchResultViewModel>>(pagedList)
        };
    }

    public async Task<CustomerPublicTechProfileViewModel?> GetPublicTechnicianProfileAsync(int technicianId)
    {
        var tech = await context.Technicians
            .AsNoTracking()
            .Include(t => t.Service)
            .Include(t => t.ServiceAreas)
            .Include(t => t.Documents)
            .Include(t => t.Reviews)
                .ThenInclude(r => r.Customer)
            .FirstOrDefaultAsync(t => t.Id == technicianId);

        if (tech == null || !tech.IsEligibleForBooking()) return null;

        return mapper.Map<CustomerPublicTechProfileViewModel>(tech);
    }

    // =========================================================================
    // 2. Booking & Tracking Service
    // =========================================================================
    public async Task<CreateBookingViewModel?> GetBookingFormAsync(int technicianId, int customerId)
    {
        var tech = await context.Technicians
            .AsNoTracking()
            .Include(t => t.Service)
            .Include(t => t.AvailabilitySlots)
            .FirstOrDefaultAsync(t => t.Id == technicianId);

        if (tech == null || !tech.IsEligibleForBooking()) return null;

        var customer = await context.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == customerId);

        if (customer != null && customer.AccountStatus != AccountStatus.Active)
        {
            return null;
        }

        var availableSlots = tech.AvailabilitySlots
            .Where(s => s.SlotType == SlotType.Available && !s.IsLocked && s.StartTime >= DateTime.UtcNow)
            .OrderBy(s => s.StartTime)
            .Select(s => s.StartTime)
            .ToList();

        if (!availableSlots.Any())
        {
            // Fallback default slots for demo purposes
            availableSlots.Add(DateTime.UtcNow.AddDays(1).Date.AddHours(10));
            availableSlots.Add(DateTime.UtcNow.AddDays(1).Date.AddHours(14));
            availableSlots.Add(DateTime.UtcNow.AddDays(2).Date.AddHours(11));
        }

        return new CreateBookingViewModel
        {
            TechnicianId = tech.Id,
            TechnicianName = tech.FullName,
            ServiceName = tech.Service?.NameAr ?? "خدمة صيانة",
            InspectionDepositAmount = tech.Service?.InspectionFee ?? 150m,
            Governorate = customer?.Governorate ?? "القاهرة",
            District = customer?.District ?? "مدينة نصر",
            AddressDetails = customer?.AddressDetails ?? string.Empty,
            PreferredDate = availableSlots.FirstOrDefault(),
            AvailableSlots = availableSlots
        };
    }

    private async Task<bool> IsCustomerSuspendedAsync(int customerId)
    {
        var customer = await context.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == customerId);
        return customer != null && customer.AccountStatus != AccountStatus.Active;
    }

    public async Task<int> CreateBookingRequestAsync(CreateBookingViewModel input, int customerId)
    {
        if (await IsCustomerSuspendedAsync(customerId))
        {
            throw new InvalidOperationException("تم تجميد حسابك من قِبل الإدارة ولا يمكنك إنشاء طلبات جديدة.");
        }

        var tech = await context.Technicians
            .Include(t => t.Service)
            .Include(t => t.AvailabilitySlots)
            .FirstOrDefaultAsync(t => t.Id == input.TechnicianId);

        if (tech == null) return 0;
        if (!tech.IsEligibleForBooking())
        {
            throw new InvalidOperationException("هذا الفني غير متاح أو غير موثق لاستقبال الحجوزات حالياً.");
        }

        var deposit = tech.Service?.InspectionFee ?? 150m;
        var orderNumber = $"BK-{Random.Shared.Next(100000, 999999)}";

        var booking = new Booking
        {
            OrderNumber = orderNumber,
            CustomerId = customerId,
            TechnicianId = input.TechnicianId,
            ServiceId = tech.ServiceId,
            ProblemDescription = input.ProblemDescription,
            Governorate = input.Governorate,
            District = input.District,
            AddressDetails = input.AddressDetails,
            Latitude = input.Latitude,
            Longitude = input.Longitude,
            PreferredDate = input.PreferredDate,
            DepositAmount = deposit,
            Status = BookingStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        if (!string.IsNullOrWhiteSpace(input.AttachmentUrl))
        {
            booking.Media.Add(new BookingMedia
            {
                FileUrl = input.AttachmentUrl
            });
        }

        // Soft-lock 10 minutes slot
        var slot = tech.AvailabilitySlots
            .FirstOrDefault(s => s.StartTime.Date == input.PreferredDate.Date && Math.Abs((s.StartTime - input.PreferredDate).TotalHours) <= 2);

        if (slot != null)
        {
            slot.IsLocked = true;
            slot.LockedByCustomerId = customerId;
            slot.LockExpiresAt = DateTime.UtcNow.AddMinutes(10);
        }

        context.Bookings.Add(booking);
        await context.SaveChangesAsync();

        return booking.Id;
    }

    public async Task<BookingCheckoutViewModel?> GetCheckoutDetailsAsync(int bookingId, int customerId)
    {
        var booking = await context.Bookings
            .AsNoTracking()
            .Include(b => b.Technician)
                .ThenInclude(t => t!.Service)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.CustomerId == customerId);

        if (booking == null) return null;

        var lockExpiresAt = DateTime.UtcNow.AddMinutes(10);
        var secondsRemaining = (int)Math.Max(0, (lockExpiresAt - DateTime.UtcNow).TotalSeconds);

        return new BookingCheckoutViewModel
        {
            BookingId = booking.Id,
            OrderNumber = booking.OrderNumber,
            TechnicianName = booking.Technician?.FullName ?? "الفني المعتمد",
            ServiceName = booking.Technician?.Service?.NameAr ?? "خدمة صيانة منزلية",
            ScheduledDateTime = booking.ConfirmedDateTime ?? booking.PreferredDate ?? DateTime.UtcNow.AddDays(1),
            DepositAmount = booking.DepositAmount,
            LockExpiresAt = lockExpiresAt,
            SecondsRemaining = secondsRemaining,
            Governorate = booking.Governorate,
            District = booking.District,
            Latitude = booking.Latitude,
            Longitude = booking.Longitude,
            Status = booking.Status
        };
    }

    public async Task<(bool Success, string? ErrorMessage)> ConfirmBookingDepositPaymentAsync(
        int bookingId, 
        string paymentMethod, 
        int customerId, 
        PaymentLocationDto? location = null)
    {
        if (await IsCustomerSuspendedAsync(customerId))
        {
            return (false, "تم تجميد حسابك من قِبل الإدارة ولا يمكنك إتمام عمليات الدفع.");
        }

        var booking = await context.Bookings
            .Include(b => b.Technician)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.CustomerId == customerId);

        if (booking == null) return (false, "بيانات الحجز غير موجودة أو غير مصرح لك بهذا الإجراء.");

        if (booking.Status == BookingStatus.Confirmed || booking.Status == BookingStatus.InProgress || booking.Status == BookingStatus.Completed)
        {
            return (false, "تم سداد عربون الكشف وتأكيد هذا الحجز بالفعل مسبقاً.");
        }

        if (booking.Status == BookingStatus.Rejected)
        {
            return (false, "لا يمكن سداد العربون لأن الفني اعتذر عن هذا الحجز.");
        }

        if (booking.Status == BookingStatus.Cancelled)
        {
            return (false, "هذا الحجز ملغي.");
        }

        // Geolocation Verification
        var locResult = GeolocationHelper.ValidatePaymentLocation(location, booking.Latitude, booking.Longitude);
        if (!locResult.IsValid)
        {
            return (false, locResult.ErrorMessage);
        }

        string gatewayRef;
        if (paymentMethod.Equals("CreditCard", StringComparison.OrdinalIgnoreCase) || paymentMethod.Contains("Stripe", StringComparison.OrdinalIgnoreCase))
        {
            if (stripePaymentService != null)
            {
                var stripeResult = await stripePaymentService.CreatePaymentIntentAsync(
                    booking.DepositAmount,
                    $"سداد عربون حجز #{booking.OrderNumber} عبر Stripe",
                    new Dictionary<string, string>
                    {
                        { "BookingId", booking.Id.ToString() },
                        { "OrderNumber", booking.OrderNumber },
                        { "PaymentType", "Deposit" }
                    });
                if (!stripeResult.Success)
                {
                    return (false, stripeResult.ErrorMessage ?? "تعذر إتمام سداد العربون عبر بوابة Stripe.");
                }
                gatewayRef = $"STRIPE-DEP-{stripeResult.PaymentIntentId}";
            }
            else
            {
                gatewayRef = $"STRIPE-DEP-pi_3M{Random.Shared.Next(10000000, 99999999)}";
            }
        }
        else
        {
            gatewayRef = $"{paymentMethod}-DEP-{Random.Shared.Next(100000, 999999)}";
        }

        booking.Status = BookingStatus.Confirmed;
        booking.ConfirmedDateTime = booking.PreferredDate;

        await using var tx = context.Database.IsRelational()
            ? await context.Database.BeginTransactionAsync()
            : null;

        var payment = new Payment
        {
            BookingId = booking.Id,
            PaymentType = PaymentType.Deposit,
            Amount = booking.DepositAmount,
            Status = PaymentStatus.Succeeded,
            PaidAt = DateTime.UtcNow,
            GatewayReference = gatewayRef,
            ClientLatitude = location?.Latitude,
            ClientLongitude = location?.Longitude,
            LocationAccuracy = location?.Accuracy,
            LocationTimestamp = locResult.LocationTimestamp,
            IsLocationVerified = locResult.IsValid,
            DistanceFromServiceKm = locResult.DistanceKm
        };

        context.Payments.Add(payment);
        await context.SaveChangesAsync();

        context.FinancialTransactions.Add(new FinancialTransaction
        {
            TransactionType = TransactionType.DepositPayment,
            Amount = booking.DepositAmount,
            BookingId = booking.Id,
            PaymentId = payment.Id,
            Description = $"سداد رسم معاينة الحجز {booking.OrderNumber} عبر {(gatewayRef.StartsWith("STRIPE") ? "Stripe Credit Card" : paymentMethod)} - تم التحقق من الموقع {(locResult.DistanceKm.HasValue ? locResult.DistanceKm.Value.ToString("N1") + " كم" : "صحيح")}",
            CreatedAt = DateTime.UtcNow
        });

        await context.SaveChangesAsync();
        if (tx != null) await tx.CommitAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage, string? CheckoutUrl, string? SessionId)> CreateDepositCheckoutSessionAsync(
        int bookingId,
        int customerId,
        PaymentLocationDto? location,
        string successUrl,
        string cancelUrl)
    {
        if (await IsCustomerSuspendedAsync(customerId))
        {
            return (false, "تم تجميد حسابك من قِبل الإدارة ولا يمكنك إتمام عمليات الدفع.", null, null);
        }

        var booking = await context.Bookings
            .Include(b => b.Technician)
            .Include(b => b.Payments)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.CustomerId == customerId);

        if (booking == null)
        {
            return (false, "بيانات الحجز غير موجودة أو غير مصرح لك بهذا الإجراء.", null, null);
        }

        if (booking.Status == BookingStatus.Pending)
        {
            return (false, "طلب الحجز ما زال قيد مراجعة الفني؛ لا يمكن إنشاء جلسة سداد قبل قبول الفني للطلب أولاً.", null, null);
        }

        if (booking.Status == BookingStatus.Confirmed || booking.Status == BookingStatus.InProgress || booking.Status == BookingStatus.Completed)
        {
            return (false, "تم سداد عربون الكشف وتأكيد هذا الحجز بالفعل مسبقاً.", null, null);
        }

        if (booking.Status == BookingStatus.Rejected)
        {
            return (false, "لا يمكن سداد العربون لأن الفني اعتذر عن هذا الحجز.", null, null);
        }

        if (booking.Status == BookingStatus.Cancelled)
        {
            return (false, "لا يمكن سداد العربون لحجز تم إلغاؤه.", null, null);
        }

        // 1. Geolocation Verification (Backend Validation)
        var locResult = GeolocationHelper.ValidatePaymentLocation(location, booking.Latitude, booking.Longitude);
        if (!locResult.IsValid)
        {
            return (false, locResult.ErrorMessage, null, null);
        }

        // 2. Prevent Duplicate Sessions within 2 minutes (Idempotency Guard)
        var existingRecentPayment = booking.Payments
            .FirstOrDefault(p => p.PaymentType == PaymentType.Deposit &&
                                 p.Status == PaymentStatus.Pending &&
                                 p.CreatedAt >= DateTime.UtcNow.AddMinutes(-2) &&
                                 !string.IsNullOrEmpty(p.GatewayReference));

        if (existingRecentPayment != null && stripePaymentService != null)
        {
            var existingSession = await stripePaymentService.GetCheckoutSessionAsync(existingRecentPayment.GatewayReference!);
            if (existingSession.Success && existingSession.Status == "open")
            {
                return (true, null, existingSession.CheckoutUrl, existingSession.SessionId);
            }
        }

        // 3. Server-calculated Amount (NEVER from client)
        var depositAmount = booking.DepositAmount;

        // 4. Create Stripe Checkout Session
        if (stripePaymentService == null)
        {
            return (false, "بوابة الدفع الإلكتروني Stripe غير مفعلة حالياً.", null, null);
        }

        var sessionRequest = new StripeCheckoutSessionRequest
        {
            BookingId = booking.Id,
            CustomerId = customerId,
            OrderNumber = booking.OrderNumber,
            AmountInEgp = depositAmount,
            Description = $"سداد عربون حجز صيانة #{booking.OrderNumber} - منصة صنعتي",
            PaymentType = "Deposit",
            SuccessUrl = successUrl,
            CancelUrl = cancelUrl,
            Metadata = new Dictionary<string, string>
            {
                { "BookingId", booking.Id.ToString() },
                { "CustomerId", customerId.ToString() },
                { "OrderNumber", booking.OrderNumber },
                { "PaymentType", "Deposit" },
                { "Latitude", (location?.Latitude ?? 0).ToString(System.Globalization.CultureInfo.InvariantCulture) },
                { "Longitude", (location?.Longitude ?? 0).ToString(System.Globalization.CultureInfo.InvariantCulture) }
            }
        };

        var sessionResult = await stripePaymentService.CreateCheckoutSessionAsync(sessionRequest);
        if (!sessionResult.Success || string.IsNullOrEmpty(sessionResult.SessionId))
        {
            return (false, sessionResult.ErrorMessage ?? "تعذر إنشاء جلسة الدفع الآمنة عبر Stripe.", null, null);
        }

        // 5. Store pending payment audit record linked to the session and verified location
        var payment = new Payment
        {
            BookingId = booking.Id,
            PaymentType = PaymentType.Deposit,
            Amount = depositAmount,
            Status = PaymentStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            GatewayReference = sessionResult.SessionId,
            ClientLatitude = location?.Latitude,
            ClientLongitude = location?.Longitude,
            LocationAccuracy = location?.Accuracy,
            LocationTimestamp = locResult.LocationTimestamp,
            IsLocationVerified = locResult.IsValid,
            DistanceFromServiceKm = locResult.DistanceKm
        };

        context.Payments.Add(payment);
        await context.SaveChangesAsync();

        return (true, null, sessionResult.CheckoutUrl, sessionResult.SessionId);
    }

    public async Task<(bool Success, string? ErrorMessage)> ProcessStripeCheckoutCompletedAsync(string sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            return (false, "معرف جلسة الدفع غير موجود.");
        }

        if (stripePaymentService == null)
        {
            return (false, "خدمة مدفوعات Stripe غير متوفرة.");
        }

        var session = await stripePaymentService.GetCheckoutSessionAsync(sessionId);
        if (!session.Success)
        {
            return (false, session.ErrorMessage ?? "جلسة الدفع غير موجودة على سيرفرات Stripe.");
        }

        // Must be paid
        if (!string.Equals(session.PaymentStatus, "paid", StringComparison.OrdinalIgnoreCase))
        {
            return (false, $"حالة جلسة الدفع في Stripe غير مكتملة بعد ({session.PaymentStatus}).");
        }

        int bookingId = 0;
        if (!string.IsNullOrEmpty(session.ClientReferenceId) && int.TryParse(session.ClientReferenceId, out var bId))
        {
            bookingId = bId;
        }
        else if (session.Metadata.TryGetValue("BookingId", out var metaBId) && int.TryParse(metaBId, out var parsedMetaId))
        {
            bookingId = parsedMetaId;
        }

        var payment = await context.Payments
            .Include(p => p.Booking)
            .FirstOrDefaultAsync(p => p.GatewayReference == sessionId || (bookingId > 0 && p.BookingId == bookingId && p.PaymentType == PaymentType.Deposit));

        if (payment == null && bookingId > 0)
        {
            var booking = await context.Bookings.FindAsync(bookingId);
            if (booking != null)
            {
                payment = new Payment
                {
                    BookingId = booking.Id,
                    PaymentType = PaymentType.Deposit,
                    Amount = session.Amount > 0 ? session.Amount : booking.DepositAmount,
                    Status = PaymentStatus.Pending,
                    GatewayReference = sessionId,
                    CreatedAt = DateTime.UtcNow
                };
                context.Payments.Add(payment);
            }
        }

        if (payment == null)
        {
            return (false, "تعذر ربط جلسة الدفع بأي حجز مسجل بالنظام.");
        }

        // Idempotency check: if payment already succeeded, do not re-process or overwrite booking status
        if (payment.Status == PaymentStatus.Succeeded)
        {
            return (true, "تم تسجيل وتأكيد سداد الحجز مسبقاً.");
        }

        await using var tx = context.Database.IsRelational()
            ? await context.Database.BeginTransactionAsync()
            : null;

        payment.Status = PaymentStatus.Succeeded;
        payment.PaidAt = DateTime.UtcNow;

        if (payment.Booking != null &&
            (payment.Booking.Status == BookingStatus.Pending || payment.Booking.Status == BookingStatus.Accepted))
        {
            payment.Booking.Status = BookingStatus.Confirmed;
            payment.Booking.ConfirmedDateTime = payment.Booking.PreferredDate;
        }

        await context.SaveChangesAsync();

        context.FinancialTransactions.Add(new FinancialTransaction
        {
            TransactionType = TransactionType.DepositPayment,
            Amount = payment.Amount,
            BookingId = payment.BookingId,
            PaymentId = payment.Id,
            Description = $"سداد رسمي لعربون الحجز #{payment.Booking?.OrderNumber} عبر Stripe Checkout Session ({sessionId})",
            CreatedAt = DateTime.UtcNow
        });

        await context.SaveChangesAsync();
        if (tx != null) await tx.CommitAsync();
        return (true, null);
    }

    public async Task<BookingTrackingViewModel?> GetBookingTrackingDetailsAsync(int bookingId, int customerId)
    {
        var booking = await context.Bookings
            .AsNoTracking()
            .Include(b => b.Technician)
                .ThenInclude(t => t!.Service)
            .Include(b => b.ExtraCostRequests)
            .Include(b => b.Invoice)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.CustomerId == customerId);

        if (booking == null) return null;

        return mapper.Map<BookingTrackingViewModel>(booking);
    }

    public async Task<CustomerBookingsListViewModel> GetCustomerBookingsArchiveAsync(
        int customerId,
        BookingStatus? status = null,
        string? filterGroup = null,
        string? searchQuery = null)
    {
        var query = context.Bookings
            .AsNoTracking()
            .Include(b => b.Technician)
                .ThenInclude(t => t!.Service)
            .Include(b => b.Invoice)
            .Include(b => b.Review)
            .Where(b => b.CustomerId == customerId)
            .AsQueryable();

        var allList = await query.OrderByDescending(b => b.CreatedAt).ToListAsync();

        var activeCount = allList.Count(b => b.Status == BookingStatus.Pending || b.Status == BookingStatus.Accepted || b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.InProgress);
        var completedCount = allList.Count(b => b.Status == BookingStatus.Completed);
        var cancelledCount = allList.Count(b => b.Status == BookingStatus.Cancelled);

        var filtered = allList;

        if (!string.IsNullOrEmpty(filterGroup))
        {
            if (filterGroup.Equals("active", StringComparison.OrdinalIgnoreCase))
            {
                filtered = filtered.Where(b => b.Status == BookingStatus.Pending || b.Status == BookingStatus.Accepted || b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.InProgress).ToList();
            }
            else if (filterGroup.Equals("completed", StringComparison.OrdinalIgnoreCase))
            {
                filtered = filtered.Where(b => b.Status == BookingStatus.Completed).ToList();
            }
            else if (filterGroup.Equals("cancelled", StringComparison.OrdinalIgnoreCase))
            {
                filtered = filtered.Where(b => b.Status == BookingStatus.Cancelled).ToList();
            }
        }
        else if (status.HasValue)
        {
            filtered = filtered.Where(b => b.Status == status.Value).ToList();
        }

        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            var s = searchQuery.Trim().ToLower();
            filtered = filtered.Where(b =>
                (b.OrderNumber != null && b.OrderNumber.ToLower().Contains(s)) ||
                (b.Technician != null && b.Technician.FullName.ToLower().Contains(s)) ||
                (b.Technician?.Service != null && b.Technician.Service.NameAr.ToLower().Contains(s))).ToList();
        }

        return new CustomerBookingsListViewModel
        {
            SelectedFilter = status,
            FilterGroup = filterGroup,
            SearchQuery = searchQuery,
            ActiveCount = activeCount,
            CompletedCount = completedCount,
            CancelledCount = cancelledCount,
            Bookings = mapper.Map<List<CustomerBookingItemViewModel>>(filtered)
        };
    }

    public async Task<bool> AcceptRescheduleAsync(int bookingId, int customerId)
    {
        var booking = await context.Bookings
            .Include(b => b.Payments)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.CustomerId == customerId);

        if (booking == null || booking.Status != BookingStatus.Rescheduled)
            return false;

        var hasPaidDeposit = booking.Payments.Any(p => p.PaymentType == PaymentType.Deposit && p.Status == PaymentStatus.Succeeded);
        if (hasPaidDeposit)
        {
            booking.Status = BookingStatus.Confirmed;
            booking.ConfirmedDateTime = booking.PreferredDate;
        }
        else
        {
            booking.Status = BookingStatus.Accepted;
        }

        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> CancelBookingAsync(int bookingId, string reason, int customerId)
    {
        var booking = await context.Bookings
            .Include(b => b.Payments)
            .Include(b => b.Technician)
                .ThenInclude(t => t!.AvailabilitySlots)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.CustomerId == customerId);

        if (booking == null || !booking.CanTransitionTo(BookingStatus.Cancelled))
            return false;

        booking.Status = BookingStatus.Cancelled;
        booking.CancelledBy = CancelledBy.Customer;
        booking.CancellationReason = reason;

        // Release availability slot if locked
        if (booking.Technician != null)
        {
            var slot = booking.Technician.AvailabilitySlots.FirstOrDefault(s => s.LockedByCustomerId == customerId);
            if (slot != null)
            {
                slot.IsLocked = false;
                slot.LockedByCustomerId = null;
                slot.LockExpiresAt = null;
            }
        }

        // Only process refund if a deposit payment was actually completed (REQ-5.8, REQ-5.9)
        var depositPayment = booking.Payments.FirstOrDefault(p => p.PaymentType == PaymentType.Deposit && p.Status == PaymentStatus.Succeeded);
        if (depositPayment != null)
        {
            var targetDate = booking.ConfirmedDateTime ?? booking.PreferredDate ?? DateTime.UtcNow;
            var hoursDiff = (targetDate - DateTime.UtcNow).TotalHours;
            var refundAmount = hoursDiff >= 24 ? depositPayment.Amount : Math.Round(depositPayment.Amount * 0.50m, 2);

            context.Refunds.Add(new Refund
            {
                PaymentId = depositPayment.Id,
                Amount = refundAmount,
                Reason = hoursDiff >= 24 ? RefundReason.CustomerCancelEarly : RefundReason.CustomerCancelLate,
                Status = RefundStatus.Completed,
                ProcessedAt = DateTime.UtcNow,
                GatewayReference = $"REF-CUST-{Random.Shared.Next(100000, 999999)}"
            });

            context.FinancialTransactions.Add(new FinancialTransaction
            {
                TransactionType = TransactionType.Refund,
                Amount = refundAmount,
                BookingId = booking.Id,
                PaymentId = depositPayment.Id,
                Description = hoursDiff >= 24
                    ? $"استرداد كامل لرسم المعاينة للحجز {booking.OrderNumber} لإلغائه قبل 24 ساعة"
                    : $"استرداد 50% لرسم المعاينة للحجز {booking.OrderNumber} لإلغائه المتأخر (أقل من 24 ساعة)",
                CreatedAt = DateTime.UtcNow
            });
        }

        await context.SaveChangesAsync();
        return true;
    }

    // =========================================================================
    // 3. Invoice & Extra Cost Service
    // =========================================================================
    public async Task<CustomerInvoiceViewModel?> GetInvoiceDetailsAsync(int bookingId, int customerId)
    {
        var invoice = await context.Invoices
            .AsNoTracking()
            .Include(i => i.Booking)
                .ThenInclude(b => b!.Technician)
                    .ThenInclude(t => t!.Service)
            .Include(i => i.Booking)
                .ThenInclude(b => b!.ExtraCostRequests)
            .Include(i => i.Items)
            .FirstOrDefaultAsync(i => i.BookingId == bookingId && i.Booking!.CustomerId == customerId);

        if (invoice == null) return null;

        var vm = mapper.Map<CustomerInvoiceViewModel>(invoice);
        if (vm != null && invoice.Booking != null)
        {
            vm.Latitude = invoice.Booking.Latitude;
            vm.Longitude = invoice.Booking.Longitude;
        }
        return vm;
    }

    public async Task<(bool Success, string? ErrorMessage)> PayInvoiceRemainingBalanceAsync(
        int bookingId, 
        string paymentMethod, 
        int customerId, 
        PaymentLocationDto? location = null)
    {
        var invoice = await context.Invoices
            .Include(i => i.Booking)
                .ThenInclude(b => b!.Technician)
                    .ThenInclude(t => t!.Wallet)
            .Include(i => i.Booking)
                .ThenInclude(b => b!.ExtraCostRequests)
            .FirstOrDefaultAsync(i => i.BookingId == bookingId && i.Booking!.CustomerId == customerId);

        if (invoice == null || invoice.PaymentStatus == InvoicePaymentStatus.Paid) 
            return (false, "الفاتورة غير متوفرة أو تم سدادها بالفعل مسبقاً.");

        // Geolocation Verification
        var locResult = GeolocationHelper.ValidatePaymentLocation(location, invoice.Booking?.Latitude, invoice.Booking?.Longitude);
        if (!locResult.IsValid)
        {
            return (false, locResult.ErrorMessage);
        }

        var deposit = invoice.Booking?.DepositAmount ?? 0m;
        var extraPaid = invoice.Booking?.ExtraCostRequests.Where(e => e.Status == ExtraCostStatus.Paid).Sum(e => e.Amount) ?? 0m;
        var remaining = Math.Max(0, invoice.TotalAmount - deposit - extraPaid);

        string gatewayRef;
        if (paymentMethod.Equals("CreditCard", StringComparison.OrdinalIgnoreCase) || paymentMethod.Contains("Stripe", StringComparison.OrdinalIgnoreCase))
        {
            if (stripePaymentService != null)
            {
                var stripeResult = await stripePaymentService.CreatePaymentIntentAsync(
                    remaining,
                    $"سداد متبقي فاتورة حجز #{invoice.Booking?.OrderNumber} عبر Stripe",
                    new Dictionary<string, string>
                    {
                        { "BookingId", bookingId.ToString() },
                        { "InvoiceId", invoice.Id.ToString() },
                        { "PaymentType", "Balance" }
                    });
                if (!stripeResult.Success)
                {
                    return (false, stripeResult.ErrorMessage ?? "تعذر إتمام سداد الفاتورة عبر بوابة Stripe.");
                }
                gatewayRef = $"STRIPE-BAL-{stripeResult.PaymentIntentId}";
            }
            else
            {
                gatewayRef = $"STRIPE-BAL-pi_3M{Random.Shared.Next(10000000, 99999999)}";
            }
        }
        else
        {
            gatewayRef = $"{paymentMethod}-BAL-{Random.Shared.Next(100000, 999999)}";
        }

        await using var tx = context.Database.IsRelational()
            ? await context.Database.BeginTransactionAsync()
            : null;

        invoice.PaymentStatus = InvoicePaymentStatus.Paid;

        if (invoice.Booking != null)
        {
            invoice.Booking.Status = BookingStatus.Completed;
            invoice.Booking.CompletedAt = DateTime.UtcNow;
        }

        // Dynamic Platform Commission from Admin settings (default 15%)
        var latestCommission = await context.CommissionSettings
            .AsNoTracking()
            .OrderByDescending(c => c.EffectiveFrom)
            .FirstOrDefaultAsync();
        var commissionRate = latestCommission?.Rate ?? 0.15m;
        var commissionAmount = invoice.TotalAmount * commissionRate;
        var technicianEarning = invoice.TotalAmount - commissionAmount;

        if (invoice.Booking?.Technician?.Wallet != null)
        {
            invoice.Booking.Technician.Wallet.Credit(technicianEarning);

            context.FinancialTransactions.Add(new FinancialTransaction
            {
                TransactionType = TransactionType.PlatformCommission,
                Amount = commissionAmount,
                BookingId = bookingId,
                Description = $"عمولة المنصة {(commissionRate * 100):N0}% من فاتورة الحجز {invoice.Booking.OrderNumber}",
                CreatedAt = DateTime.UtcNow
            });

            context.FinancialTransactions.Add(new FinancialTransaction
            {
                TransactionType = TransactionType.TechnicianEarning,
                Amount = technicianEarning,
                BookingId = bookingId,
                WalletId = invoice.Booking.Technician.Wallet.Id,
                Description = $"صافي مستحقات الفني من فاتورة الحجز {invoice.Booking.OrderNumber}",
                CreatedAt = DateTime.UtcNow
            });
        }

        var payment = new Payment
        {
            BookingId = bookingId,
            InvoiceId = invoice.Id,
            PaymentType = PaymentType.Balance,
            Amount = remaining,
            Status = PaymentStatus.Succeeded,
            PaidAt = DateTime.UtcNow,
            GatewayReference = gatewayRef,
            ClientLatitude = location?.Latitude,
            ClientLongitude = location?.Longitude,
            LocationAccuracy = location?.Accuracy,
            LocationTimestamp = locResult.LocationTimestamp,
            IsLocationVerified = locResult.IsValid,
            DistanceFromServiceKm = locResult.DistanceKm
        };

        context.Payments.Add(payment);
        await context.SaveChangesAsync();

        context.FinancialTransactions.Add(new FinancialTransaction
        {
            TransactionType = TransactionType.BalancePayment,
            Amount = remaining,
            BookingId = bookingId,
            PaymentId = payment.Id,
            Description = $"سداد متبقي فاتورة الحجز {invoice.Booking?.OrderNumber} عبر {(gatewayRef.StartsWith("STRIPE") ? "Stripe Credit Card" : paymentMethod)} - تم التحقق من الموقع {(locResult.DistanceKm.HasValue ? locResult.DistanceKm.Value.ToString("N1") + " كم" : "صحيح")}",
            CreatedAt = DateTime.UtcNow
        });

        await context.SaveChangesAsync();
        if (tx != null) await tx.CommitAsync();
        return (true, null);
    }

    public async Task<ReviewExtraCostViewModel?> GetExtraCostDetailsAsync(int bookingId, int customerId)
    {
        var req = await context.ExtraCostRequests
            .AsNoTracking()
            .Include(e => e.Booking)
                .ThenInclude(b => b!.Technician)
            .FirstOrDefaultAsync(e => e.BookingId == bookingId && e.Booking!.CustomerId == customerId);

        if (req == null) return null;

        return mapper.Map<ReviewExtraCostViewModel>(req);
    }

    public async Task<bool> RespondToExtraCostAsync(int bookingId, bool approve, int customerId)
    {
        var req = await context.ExtraCostRequests
            .Include(e => e.Booking)
            .FirstOrDefaultAsync(e => e.BookingId == bookingId && e.Booking!.CustomerId == customerId && e.Status == ExtraCostStatus.Pending);

        if (req == null) return false;

        if (approve)
        {
            req.Status = ExtraCostStatus.Paid;

            context.Payments.Add(new Payment
            {
                BookingId = bookingId,
                ExtraCostRequestId = req.Id,
                PaymentType = PaymentType.ExtraCost,
                Amount = req.Amount,
                Status = PaymentStatus.Succeeded,
                PaidAt = DateTime.UtcNow,
                GatewayReference = $"PAY-EXT-{Random.Shared.Next(100000, 999999)}"
            });

            context.FinancialTransactions.Add(new FinancialTransaction
            {
                TransactionType = TransactionType.ExtraCostPayment,
                Amount = req.Amount,
                BookingId = bookingId,
                Description = $"سداد تكلفة إضافية معتمدة للحجز {req.Booking?.OrderNumber}",
                CreatedAt = DateTime.UtcNow
            });
        }
        else
        {
            req.Status = ExtraCostStatus.Rejected;
        }

        await context.SaveChangesAsync();
        return true;
    }

    // =========================================================================
    // 4. Support, Warranty & Complaint Service
    // =========================================================================
    public async Task<SubmitReviewViewModel?> GetReviewFormAsync(int bookingId, int customerId)
    {
        var booking = await context.Bookings
            .AsNoTracking()
            .Include(b => b.Technician)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.CustomerId == customerId && b.Status == BookingStatus.Completed);

        if (booking == null) return null;

        return new SubmitReviewViewModel
        {
            BookingId = booking.Id,
            TechnicianName = booking.Technician?.FullName ?? "الفني المعتمد",
            Rating = 5
        };
    }

    public async Task<bool> SubmitReviewAsync(SubmitReviewViewModel input, int customerId)
    {
        var booking = await context.Bookings
            .Include(b => b.Technician)
                .ThenInclude(t => t!.Reviews)
            .FirstOrDefaultAsync(b => b.Id == input.BookingId && b.CustomerId == customerId && b.Status == BookingStatus.Completed);

        if (booking == null || booking.Review != null) return false;

        var review = new Review
        {
            BookingId = booking.Id,
            CustomerId = customerId,
            TechnicianId = booking.TechnicianId,
            Rating = input.Rating,
            Comment = input.Comment,
            CreatedAt = DateTime.UtcNow
        };

        context.Reviews.Add(review);

        // Recalculate average rating based strictly on visible reviews
        if (booking.Technician != null)
        {
            var allRatings = booking.Technician.Reviews.Where(r => !r.IsHidden).Select(r => r.Rating).ToList();
            allRatings.Add(input.Rating);
            booking.Technician.AverageRating = Math.Round((decimal)allRatings.Average(), 1);
        }

        await context.SaveChangesAsync();
        return true;
    }

    public async Task<SubmitWarrantyClaimViewModel?> GetWarrantyClaimFormAsync(int invoiceItemId, int customerId)
    {
        var item = await context.InvoiceItems
            .AsNoTracking()
            .Include(i => i.Invoice)
                .ThenInclude(inv => inv!.Booking)
                    .ThenInclude(b => b!.Technician)
            .FirstOrDefaultAsync(i => i.Id == invoiceItemId && i.Invoice!.Booking!.CustomerId == customerId);

        if (item == null || item.Invoice?.Booking == null || !item.Invoice.Booking.IsWarrantyActive(DateTime.UtcNow))
            return null;

        var startDate = item.Invoice.Booking.CompletedAt ?? item.Invoice.Booking.CreatedAt;
        var daysElapsed = (int)(DateTime.UtcNow - startDate).TotalDays;
        var remainingDays = Math.Max(0, 7 - daysElapsed);

        return new SubmitWarrantyClaimViewModel
        {
            InvoiceItemId = item.Id,
            BookingId = item.Invoice.BookingId,
            ItemDescription = item.Description,
            TechnicianName = item.Invoice.Booking.Technician?.FullName ?? "الفني المعتمد",
            RemainingDaysOfWarranty = remainingDays
        };
    }

    public async Task<bool> SubmitWarrantyClaimAsync(SubmitWarrantyClaimViewModel input, int customerId)
    {
        var item = await context.InvoiceItems
            .Include(i => i.Invoice)
                .ThenInclude(inv => inv!.Booking)
            .FirstOrDefaultAsync(i => i.Id == input.InvoiceItemId && i.Invoice!.Booking!.CustomerId == customerId);

        if (item?.Invoice?.Booking == null || !item.Invoice.Booking.IsWarrantyActive(DateTime.UtcNow))
            return false;

        var claim = new WarrantyRequest
        {
            InvoiceItemId = item.Id,
            CustomerId = customerId,
            Description = input.Description,
            Status = WarrantyStatus.Pending,
            RequestedAt = DateTime.UtcNow
        };

        context.WarrantyRequests.Add(claim);
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<SubmitComplaintViewModel?> GetComplaintFormAsync(int bookingId, int customerId)
    {
        var booking = await context.Bookings
            .AsNoTracking()
            .Include(b => b.Technician)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.CustomerId == customerId);

        if (booking == null) return null;

        var customer = await context.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == customerId);

        return new SubmitComplaintViewModel
        {
            BookingId = booking.Id,
            OrderNumber = booking.OrderNumber,
            TechnicianName = booking.Technician?.FullName ?? "الفني المعتمد",
            ContactPhone = customer?.PhoneNumber ?? string.Empty
        };
    }

    public async Task<bool> SubmitComplaintAsync(SubmitComplaintViewModel input, int customerId)
    {
        var booking = await context.Bookings
            .FirstOrDefaultAsync(b => b.Id == input.BookingId && b.CustomerId == customerId);

        if (booking == null) return false;

        var complaint = new Complaint
        {
            BookingId = booking.Id,
            CustomerId = customerId,
            TechnicianId = booking.TechnicianId,
            ComplaintType = input.ComplaintType,
            Details = input.Details,
            ContactPhone = input.ContactPhone,
            AttachmentUrls = input.AttachmentUrls ?? string.Empty,
            Status = ComplaintStatus.Open,
            Severity = Severity.Normal,
            CreatedAt = DateTime.UtcNow
        };

        context.Complaints.Add(complaint);
        await context.SaveChangesAsync();
        return true;
    }

    // =========================================================================
    // 5. Customer Profile & Mock Context Service
    // =========================================================================
    public async Task<CustomerProfileViewModel> GetCustomerProfileAsync(int customerId)
    {
        var customer = await context.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == customerId);

        if (customer == null) return new CustomerProfileViewModel();

        return mapper.Map<CustomerProfileViewModel>(customer);
    }

    public async Task<bool> UpdateProfileAsync(CustomerProfileViewModel input, int customerId)
    {
        var customer = await context.Customers.FirstOrDefaultAsync(c => c.Id == customerId);
        if (customer == null) return false;

        customer.FullName = input.FullName;
        customer.PhoneNumber = input.PhoneNumber;
        customer.Governorate = input.Governorate;
        customer.District = input.District;
        customer.AddressDetails = input.AddressDetails;

        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> AddSavedAddressAsync(CustomerAddressViewModel input, int customerId)
    {
        var customer = await context.Customers.FirstOrDefaultAsync(c => c.Id == customerId);
        if (customer == null) return false;

        customer.Governorate = input.Governorate;
        customer.District = input.District;
        customer.AddressDetails = $"{input.Title}: {input.StreetDetails}";

        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteSavedAddressAsync(int customerId, string addressTitle)
    {
        var customer = await context.Customers.FirstOrDefaultAsync(c => c.Id == customerId);
        if (customer == null) return false;

        customer.AddressDetails = string.Empty;
        await context.SaveChangesAsync();
        return true;
    }

    public Task<AiDiagnosisViewModel> DiagnoseProblemAsync(string imageUrl, string userDescription)
    {
        var lower = userDescription.ToLower();
        string title;
        string specialty;
        int serviceId;
        decimal minCost;
        decimal maxCost;
        List<string> safetyTips = [];

        if (lower.Contains("كهربا") || lower.Contains("فيشة") || lower.Contains("شورت") || lower.Contains("لمبة") || lower.Contains("سلك") || lower.Contains("مفتاح"))
        {
            title = "عطل كهربائي محتمل في التوصيلات أو لوحة المفاتيح";
            specialty = "كهرباء وتأسيس";
            serviceId = 2;
            minCost = 150m;
            maxCost = 400m;
            safetyTips = ["افصل المفتاح العمومي فوراً في حالة وجود شرز أو رائحة حريق", "لا تلمس أي أسلاك مكشوفة بيدك المجردة", "تأكد من جفاف يديك والأرضية المحيطة"];
        }
        else if (lower.Contains("تكييف") || lower.Contains("فريون") || lower.Contains("تبريد") || lower.Contains("فلتر") || lower.Contains("كمبروسر"))
        {
            title = "ضعف كفاءة تبريد أو انسداد في فلاتر التكييف";
            specialty = "تكييف وتبريد";
            serviceId = 3;
            minCost = 200m;
            maxCost = 650m;
            safetyTips = ["أوقف تشغيل التكييف إذا كان هناك تنقيط مياه كثيف داخل الغرفة", "تأكد من إغلاق النوافذ لعدم إجهاد الكمبروسر"];
        }
        else if (lower.Contains("باب") || lower.Contains("كالون") || lower.Contains("مطبخ") || lower.Contains("خشب") || lower.Contains("نجار"))
        {
            title = "خلل في ميكانيكية الكالون أو مفصلات الأبواب الخشبية";
            specialty = "نجارة وتركيبات";
            serviceId = 4;
            minCost = 120m;
            maxCost = 350m;
            safetyTips = ["لا تستخدم القوة المفرطة مع المفتاح داخل الكالون لتفادي كسره", "تأكد من عدم وجود أطفال بالقرب من الأبواب العالقة"];
        }
        else
        {
            // Default: Plumbing
            title = "تسريب مياه أو تلف في محبس / خلاط السباكة";
            specialty = "سباكة وصيانة صحية";
            serviceId = 1;
            minCost = 150m;
            maxCost = 350m;
            safetyTips = ["أغلق المحبس العمومي لتغذية المياه للحد من التسريب فوراً", "ضع إناء أو منشفة أسفل مكان التسريب لحماية الأرضيات"];
        }

        var result = new AiDiagnosisViewModel
        {
            UploadedImageUrl = imageUrl,
            DetectedProblemTitle = title,
            ProblemDescription = $"بناءً على فحص الأعراض المدخلة ({userDescription})، تم تشخيص العطل بنجاح وترشيح أفضل الفنيين المعتمدين لحله.",
            RecommendedSpecialty = specialty,
            RecommendedServiceId = serviceId,
            EstimatedMinCost = minCost,
            EstimatedMaxCost = maxCost,
            SafetyTips = safetyTips
        };

        return Task.FromResult(result);
    }

    public async Task<List<San3ty.Domain.Entities.Models.Customer>> GetAllMockCustomersAsync()
    {
        return await context.Customers.AsNoTracking().ToListAsync();
    }

    public async Task<San3ty.Domain.Entities.Models.Customer?> GetCurrentMockCustomerAsync(int customerId)
    {
        return await context.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == customerId);
    }
}
