using AutoMapper;
using Microsoft.EntityFrameworkCore;
using San3ty.Application.Interfaces;
using San3ty.Application.Interfaces.Technicians;
using San3ty.Application.ViewModels.Technician;
using San3ty.Application.Interfaces.Repositories;
using San3ty.Domain.Entities.Models;
using San3ty.Domain.Enums;
using San3ty.Domain.Services;
using San3ty.Infrastructure.Data;
using San3ty.Infrastructure.Repositories;

namespace San3ty.Infrastructure.Services;

public class TechnicianService :
    ITechnicianDashboardService,
    IBookingService,
    IBookingCostService,
    ICalendarService,
    IWalletService,
    IReviewService,
    ITechnicianProfileService,
    ITechnicianRegistrationService,
    ITechnicianMockService
{
    private readonly AppDbContext context;
    private readonly IMapper mapper;
    private readonly ITechnicianRepository technicianRepository;
    private readonly IBookingRepository bookingRepository;
    private readonly IInvoiceRepository invoiceRepository;
    private readonly IUserRepository userRepository;

    public TechnicianService(AppDbContext context, IMapper mapper)
        : this(context, mapper, null, null, null, null)
    {
    }

    public TechnicianService(
        AppDbContext context,
        IMapper mapper,
        ITechnicianRepository? technicianRepository = null,
        IBookingRepository? bookingRepository = null,
        IInvoiceRepository? invoiceRepository = null,
        IUserRepository? userRepository = null)
    {
        this.context = context;
        this.mapper = mapper;
        this.technicianRepository = technicianRepository ?? new TechnicianRepository(context);
        this.bookingRepository = bookingRepository ?? new BookingRepository(context);
        this.invoiceRepository = invoiceRepository ?? new InvoiceRepository(context);
        this.userRepository = userRepository ?? new UserRepository(context);
    }
    public async Task<TechnicianDashboardViewModel> GetDashboardAsync(int technicianId)
    {
        var tech = await context.Technicians
            .AsNoTracking()
            .Include(t => t.Service)
            .Include(t => t.Wallet)
            .Include(t => t.Violations)
            .FirstOrDefaultAsync(t => t.Id == technicianId);

        if (tech == null) return new TechnicianDashboardViewModel();

        var vm = mapper.Map<TechnicianDashboardViewModel>(tech);

        var bookings = await context.Bookings
            .AsNoTracking()
            .Include(b => b.Customer)
            .Include(b => b.ExtraCostRequests)
            .Include(b => b.Invoice)
            .Where(b => b.TechnicianId == technicianId)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();

        vm.IncomingBookings = mapper.Map<List<BookingItemViewModel>>(bookings.Where(b => b.Status == BookingStatus.Pending).Take(5));
        vm.ActiveBookings = mapper.Map<List<BookingItemViewModel>>(bookings.Where(b => b.Status == BookingStatus.Accepted || b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.InProgress));
        vm.RecentCompleted = mapper.Map<List<BookingItemViewModel>>(bookings.Where(b => b.Status == BookingStatus.Completed).Take(5));

        return vm;
    }

    public async Task<List<BookingItemViewModel>> GetIncomingBookingsAsync(int technicianId)
    {
        var bookings = await context.Bookings
            .AsNoTracking()
            .Include(b => b.Customer)
            .Include(b => b.ExtraCostRequests)
            .Include(b => b.Invoice)
            .Where(b => b.TechnicianId == technicianId && b.Status == BookingStatus.Pending)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();

        return mapper.Map<List<BookingItemViewModel>>(bookings);
    }

    public async Task<List<BookingItemViewModel>> GetActiveBookingsAsync(int technicianId)
    {
        var bookings = await context.Bookings
            .AsNoTracking()
            .Include(b => b.Customer)
            .Include(b => b.ExtraCostRequests)
            .Include(b => b.Invoice)
            .Where(b => b.TechnicianId == technicianId && (b.Status == BookingStatus.Accepted || b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.InProgress))
            .OrderBy(b => b.ConfirmedDateTime ?? b.PreferredDate)
            .ToListAsync();

        return mapper.Map<List<BookingItemViewModel>>(bookings);
    }

    public async Task<List<BookingItemViewModel>> GetBookingHistoryAsync(int technicianId, BookingStatus? status = null)
    {
        var query = context.Bookings
            .AsNoTracking()
            .Include(b => b.Customer)
            .Include(b => b.ExtraCostRequests)
            .Include(b => b.Invoice)
            .Where(b => b.TechnicianId == technicianId);

        if (status.HasValue)
        {
            query = query.Where(b => b.Status == status.Value);
        }

        var list = await query.OrderByDescending(b => b.CreatedAt).ToListAsync();
        return mapper.Map<List<BookingItemViewModel>>(list);
    }

    public async Task<BookingDetailsViewModel?> GetBookingDetailsAsync(int bookingId, int technicianId)
    {
        var booking = await context.Bookings
            .AsNoTracking()
            .Include(b => b.Customer)
            .Include(b => b.ExtraCostRequests)
            .Include(b => b.Invoice)
                .ThenInclude(i => i!.Items)
            .Include(b => b.Review)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.TechnicianId == technicianId);

        return booking == null ? null : mapper.Map<BookingDetailsViewModel>(booking);
    }

    public async Task<bool> AcceptBookingAsync(int bookingId, int technicianId)
    {
        var booking = await context.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId && b.TechnicianId == technicianId);
        if (booking == null || !booking.CanTransitionTo(BookingStatus.Accepted)) return false;

        booking.Status = BookingStatus.Accepted;
        await context.SaveChangesAsync();
        return true;
    }

    // رفض أو اعتذار الفني عن الحجز مع استرداد كامل العربون 100% للعميل (REQ-4.1)
    public async Task<bool> RejectBookingAsync(int bookingId, int technicianId, string reason)
    {
        var booking = await context.Bookings
            .Include(b => b.Payments)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.TechnicianId == technicianId);
        if (booking == null || !booking.CanTransitionTo(BookingStatus.Rejected)) return false;

        booking.Status = BookingStatus.Rejected;
        booking.CancellationReason = reason;
        booking.CancelledBy = CancelledBy.Technician;

        // استرداد كامل لمبلغ العربون 100% فقط إذا كان العميل قد سدده فعلاً
        var depositPayment = booking.Payments.FirstOrDefault(p => p.PaymentType == PaymentType.Deposit && p.Status == PaymentStatus.Succeeded);

        if (depositPayment != null)
        {
            var refundAmount = depositPayment.Amount;
            var refund = new Refund
            {
                PaymentId = depositPayment.Id,
                Amount = refundAmount,
                Reason = RefundReason.TechnicianCancel,
                Status = RefundStatus.Completed,
                ProcessedAt = DateTime.UtcNow,
                GatewayReference = $"REF-TECH-REJ-{Random.Shared.Next(100000, 999999)}"
            };
            context.Refunds.Add(refund);

            context.FinancialTransactions.Add(new FinancialTransaction
            {
                TransactionType = TransactionType.Refund,
                Amount = refundAmount,
                BookingId = booking.Id,
                PaymentId = depositPayment.Id,
                Description = $"استرداد كامل لعربون الكشف ({refundAmount} ج.م) للعميل بسبب اعتذار الفني عن الطلب #{booking.OrderNumber}",
                CreatedAt = DateTime.UtcNow
            });
        }

        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ProposeRescheduleAsync(int bookingId, int technicianId, DateTime newDate, TimeSlot newSlot)
    {
        var booking = await context.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId && b.TechnicianId == technicianId);
        if (booking == null || !booking.CanTransitionTo(BookingStatus.Rescheduled)) return false;

        booking.Status = BookingStatus.Rescheduled;
        booking.PreferredDate = newDate;
        booking.PreferredTimeSlot = newSlot;
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> StartServiceAsync(int bookingId, int technicianId)
    {
        var booking = await context.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId && b.TechnicianId == technicianId);
        if (booking == null || booking.Status != BookingStatus.Confirmed || !booking.CanTransitionTo(BookingStatus.InProgress)) return false;

        booking.Status = BookingStatus.InProgress;
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<RequestExtraCostViewModel?> GetExtraCostRequestFormAsync(int bookingId, int technicianId)
    {
        var booking = await context.Bookings
            .AsNoTracking()
            .Include(b => b.Customer)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.TechnicianId == technicianId);

        return booking == null ? null : mapper.Map<RequestExtraCostViewModel>(booking);
    }

    public async Task<bool> RequestExtraCostAsync(RequestExtraCostViewModel model, int technicianId)
    {
        var booking = await context.Bookings.FirstOrDefaultAsync(b => b.Id == model.BookingId && b.TechnicianId == technicianId);
        if (booking == null || booking.Status != BookingStatus.InProgress) return false;

        var extra = mapper.Map<ExtraCostRequest>(model);

        context.ExtraCostRequests.Add(extra);
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<IssueInvoiceViewModel?> GetIssueInvoiceFormAsync(int bookingId, int technicianId)
    {
        var booking = await context.Bookings
            .AsNoTracking()
            .Include(b => b.Customer)
            .Include(b => b.ExtraCostRequests)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.TechnicianId == technicianId);

        if (booking == null) return null;
        var vm = mapper.Map<IssueInvoiceViewModel>(booking);
        if (vm.Items.Count == 0)
        {
            vm.Items.Add(new InvoiceItemInputViewModel { ItemType = ItemType.SparePart });
        }
        return vm;
    }

    public async Task<bool> IssueInvoiceAsync(IssueInvoiceViewModel model, int technicianId)
    {
        var booking = await context.Bookings
            .Include(b => b.ExtraCostRequests)
            .Include(b => b.Invoice)
            .FirstOrDefaultAsync(b => b.Id == model.BookingId && b.TechnicianId == technicianId);

        if (booking == null || booking.Invoice != null || booking.Status != BookingStatus.InProgress) return false;

        var latestCommission = await context.CommissionSettings
            .AsNoTracking()
            .OrderByDescending(c => c.EffectiveFrom)
            .FirstOrDefaultAsync();
        var commissionRate = latestCommission?.Rate ?? 0.15m;

        var invoice = new Invoice
        {
            BookingId = model.BookingId,
            InspectionFee = model.InspectionFee,
            RepairCost = model.RepairCost,
            DepositPaid = model.DepositPaid,
            ExtraCostPaid = model.ExtraCostPaid,
            CommissionRate = commissionRate,
            TechnicalNotes = model.TechnicalNotes,
            PaymentStatus = InvoicePaymentStatus.Unpaid,
            IssuedAt = DateTime.UtcNow
        };

        // Add standard inspection and repair items
        invoice.Items.Add(new InvoiceItem
        {
            ItemType = ItemType.InspectionFee,
            Description = "رسوم الكشف والمعاينة الموحدة",
            Amount = model.InspectionFee
        });

        invoice.Items.Add(new InvoiceItem
        {
            ItemType = ItemType.Repair,
            Description = "تكلفة الإصلاح والمصنعية الميدانية",
            Amount = model.RepairCost
        });

        // Add additional items (spare parts, etc.)
        foreach (var item in model.Items.Where(i => i.Amount > 0 && !string.IsNullOrWhiteSpace(i.Description)))
        {
            invoice.Items.Add(mapper.Map<InvoiceItem>(item));
        }

        // Add paid extra costs as items
        foreach (var extra in booking.ExtraCostRequests.Where(e => e.Status == ExtraCostStatus.Paid))
        {
            invoice.Items.Add(new InvoiceItem
            {
                ItemType = ItemType.ExtraCost,
                Description = $"تكلفة إضافية معتمدة: {extra.Description}",
                Amount = extra.Amount
            });
        }

        invoice.Recalculate();
        booking.Status = BookingStatus.Completed;
        booking.CompletedAt = DateTime.UtcNow;
        context.Invoices.Add(invoice);
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<CancelBookingViewModel?> GetCancelBookingFormAsync(int bookingId, int technicianId)
    {
        var booking = await context.Bookings
            .AsNoTracking()
            .Include(b => b.Customer)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.TechnicianId == technicianId);

        return booking == null ? null : mapper.Map<CancelBookingViewModel>(booking);
    }

    public async Task<bool> CancelBookingAsync(CancelBookingViewModel model, int technicianId)
    {
        var booking = await context.Bookings
            .Include(b => b.Payments)
            .Include(b => b.Technician)
                .ThenInclude(t => t!.AvailabilitySlots)
            .FirstOrDefaultAsync(b => b.Id == model.BookingId && b.TechnicianId == technicianId);
        if (booking == null || !booking.CanTransitionTo(BookingStatus.Cancelled)) return false;

        var appointmentTime = booking.ConfirmedDateTime ?? booking.PreferredDate ?? DateTime.UtcNow;
        var calc = CancellationPolicy.Calculate(CancelledBy.Technician, booking.DepositAmount, appointmentTime, DateTime.UtcNow);

        booking.Status = BookingStatus.Cancelled;
        booking.CancelledBy = CancelledBy.Technician;
        booking.CancellationReason = model.Reason;

        // Release any locked availability slot for this booking's customer
        if (booking.Technician != null)
        {
            var slot = booking.Technician.AvailabilitySlots.FirstOrDefault(s => s.LockedByCustomerId == booking.CustomerId);
            if (slot != null)
            {
                slot.IsLocked = false;
                slot.LockedByCustomerId = null;
                slot.LockExpiresAt = null;
            }
        }

        // Full refund to customer if deposit was paid
        var depositPayment = booking.Payments.FirstOrDefault(p => p.PaymentType == PaymentType.Deposit && p.Status == PaymentStatus.Succeeded);
        if (depositPayment != null)
        {
            context.Refunds.Add(new Refund
            {
                PaymentId = depositPayment.Id,
                Amount = depositPayment.Amount,
                Reason = RefundReason.TechnicianCancel,
                Status = RefundStatus.Completed,
                ProcessedAt = DateTime.UtcNow,
                GatewayReference = $"REF-TECH-CXL-{Random.Shared.Next(100000, 999999)}"
            });

            context.FinancialTransactions.Add(new FinancialTransaction
            {
                TransactionType = TransactionType.Refund,
                Amount = depositPayment.Amount,
                BookingId = booking.Id,
                PaymentId = depositPayment.Id,
                Description = $"استرداد كامل لعربون الكشف ({depositPayment.Amount:N0} ج.م) لإلغاء الفني للطلب #{booking.OrderNumber}",
                CreatedAt = DateTime.UtcNow
            });
        }

        var shouldSuspendForStrikes = false;
        // If late cancellation, record violation per REQ-5.11
        if (calc.IsLateCancellation)
        {
            context.Violations.Add(new Violation
            {
                TechnicianId = technicianId,
                BookingId = booking.Id,
                ViolationType = ViolationType.LateCancellation,
                OccurredAt = DateTime.UtcNow
            });

            // Check auto-suspend rule (3 violations in 30 days) per REQ-5.12
            var thirtyDaysAgo = DateTime.UtcNow.AddDays(-30);
            var violationsCount = await context.Violations
                .CountAsync(v => v.TechnicianId == technicianId && v.OccurredAt >= thirtyDaysAgo);

            if (violationsCount + 1 >= 3)
            {
                shouldSuspendForStrikes = true;
            }
        }

        await context.SaveChangesAsync();

        if (shouldSuspendForStrikes)
        {
            await userRepository.UpdateUserStatusAsync(technicianId, AccountStatus.Suspended);
        }

        return true;
    }

    public async Task<TechnicianCalendarViewModel> GetCalendarAsync(int technicianId)
    {
        var slots = await context.AvailabilitySlots
            .AsNoTracking()
            .Where(s => s.TechnicianId == technicianId)
            .OrderBy(s => s.StartTime)
            .ToListAsync();

        return new TechnicianCalendarViewModel
        {
            TechnicianId = technicianId,
            Slots = mapper.Map<List<AvailabilitySlotViewModel>>(slots)
        };
    }

    public async Task<bool> AddSlotAsync(int technicianId, AddSlotInputViewModel model)
    {
        var slot = mapper.Map<AvailabilitySlot>(model);
        slot.TechnicianId = technicianId;

        context.AvailabilitySlots.Add(slot);
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteSlotAsync(int slotId, int technicianId)
    {
        var slot = await context.AvailabilitySlots.FirstOrDefaultAsync(s => s.Id == slotId && s.TechnicianId == technicianId);
        if (slot == null) return false;

        context.AvailabilitySlots.Remove(slot);
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<TechnicianWalletViewModel> GetWalletAsync(int technicianId)
    {
        var wallet = await context.Wallets
            .AsNoTracking()
            .Include(w => w.Transactions)
            .Include(w => w.WithdrawalRequests)
            .FirstOrDefaultAsync(w => w.TechnicianId == technicianId);

        return wallet == null ? new TechnicianWalletViewModel() : mapper.Map<TechnicianWalletViewModel>(wallet);
    }

    public async Task<bool> RequestWithdrawalAsync(int technicianId, decimal amount)
    {
        var wallet = await context.Wallets.FirstOrDefaultAsync(w => w.TechnicianId == technicianId);
        if (wallet == null || amount < 100) return false;

        var pendingAmount = await context.WithdrawalRequests
            .Where(w => w.WalletId == wallet.Id && w.Status == WithdrawalStatus.Pending)
            .SumAsync(w => (decimal?)w.Amount) ?? 0m;

        var availableBalance = wallet.Balance - pendingAmount;
        if (availableBalance < amount) return false;

        var request = new WithdrawalRequest
        {
            WalletId = wallet.Id,
            Amount = amount,
            Status = WithdrawalStatus.Pending,
            RequestedAt = DateTime.UtcNow
        };

        context.WithdrawalRequests.Add(request);
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<TechnicianReviewsViewModel> GetReviewsAsync(int technicianId)
    {
        var tech = await context.Technicians.AsNoTracking().FirstOrDefaultAsync(t => t.Id == technicianId);
        var reviews = await context.Reviews
            .AsNoTracking()
            .Include(r => r.Customer)
            .Where(r => r.TechnicianId == technicianId && !r.IsHidden)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        return new TechnicianReviewsViewModel
        {
            AverageRating = tech?.AverageRating ?? 0m,
            TotalReviews = reviews.Count,
            Reviews = mapper.Map<List<ReviewItemViewModel>>(reviews)
        };
    }

    public async Task<TechnicianProfileViewModel> GetProfileAsync(int technicianId)
    {
        var tech = await context.Technicians
            .AsNoTracking()
            .Include(t => t.Service)
            .Include(t => t.ServiceAreas)
            .Include(t => t.Documents)
            .FirstOrDefaultAsync(t => t.Id == technicianId);

        return tech == null ? new TechnicianProfileViewModel() : mapper.Map<TechnicianProfileViewModel>(tech);
    }

    public async Task<bool> UpdateProfileAsync(TechnicianProfileViewModel model, int technicianId)
    {
        var tech = await context.Technicians.FindAsync(technicianId);
        if (tech == null) return false;

        mapper.Map(model, tech);
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> UploadDocumentAsync(int technicianId, DocumentType documentType, string fileUrl)
    {
        if (string.IsNullOrWhiteSpace(fileUrl)) return false;

        var tech = await context.Technicians
            .Include(t => t.Documents)
            .FirstOrDefaultAsync(t => t.Id == technicianId);
        if (tech == null) return false;

        var existingDoc = tech.Documents.FirstOrDefault(d => d.DocumentType == documentType);
        if (existingDoc != null)
        {
            existingDoc.FileUrl = fileUrl;
            existingDoc.UploadedAt = DateTime.UtcNow;
            existingDoc.ReviewStatus = DocReviewStatus.Pending;
            existingDoc.ReviewNote = null;
        }
        else
        {
            context.TechnicianDocuments.Add(new TechnicianDocument
            {
                TechnicianId = technicianId,
                DocumentType = documentType,
                FileUrl = fileUrl,
                UploadedAt = DateTime.UtcNow,
                ReviewStatus = DocReviewStatus.Pending
            });
        }

        if (documentType == DocumentType.PersonalPhoto)
        {
            tech.ProfilePhotoUrl = fileUrl;
        }

        // Re-submit for verification if technician was previously rejected
        if (tech.VerificationStatus == VerificationStatus.Rejected)
        {
            tech.VerificationStatus = VerificationStatus.Pending;
        }

        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> AddServiceAreaAsync(int technicianId, string governorate, string district)
    {
        if (string.IsNullOrWhiteSpace(governorate) || string.IsNullOrWhiteSpace(district)) return false;

        var exists = await context.ServiceAreas.AnyAsync(a => a.TechnicianId == technicianId && a.Governorate == governorate && a.District == district);
        if (exists) return false;

        context.ServiceAreas.Add(new ServiceArea
        {
            TechnicianId = technicianId,
            Governorate = governorate,
            District = district
        });

        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteServiceAreaAsync(int areaId, int technicianId)
    {
        var area = await context.ServiceAreas.FirstOrDefaultAsync(a => a.Id == areaId && a.TechnicianId == technicianId);
        if (area == null) return false;

        context.ServiceAreas.Remove(area);
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<TechnicianAccountStatusViewModel> GetAccountStatusAsync(int technicianId)
    {
        var tech = await context.Technicians
            .AsNoTracking()
            .Include(t => t.Violations)
                .ThenInclude(v => v.Booking)
            .FirstOrDefaultAsync(t => t.Id == technicianId);

        return tech == null ? new TechnicianAccountStatusViewModel() : mapper.Map<TechnicianAccountStatusViewModel>(tech);
    }

    public async Task<List<Technician>> GetAllMockTechniciansAsync()
    {
        return await context.Technicians
            .AsNoTracking()
            .Include(t => t.Service)
            .ToListAsync();
    }

    public async Task<List<Service>> GetAllServicesAsync()
    {
        return await context.Services.AsNoTracking().OrderBy(s => s.Id).ToListAsync();
    }

    public async Task<int> CreateTechnicianAsync(CreateTechnicianViewModel model)
    {
        var service = await context.Services.FindAsync(model.ServiceId);
        if (service == null) return 0;

        var technician = mapper.Map<Technician>(model);

        technician.Wallet = new Wallet
        {
            Balance = 0,
            UpdatedAt = DateTime.UtcNow
        };

        technician.ServiceAreas.Add(new ServiceArea
        {
            Governorate = model.Governorate,
            District = model.District
        });

        technician.AvailabilitySlots.Add(new AvailabilitySlot
        {
            StartTime = DateTime.UtcNow.Date.AddDays(1).AddHours(9),
            EndTime = DateTime.UtcNow.Date.AddDays(1).AddHours(14),
            SlotType = SlotType.Available
        });

        technician.AvailabilitySlots.Add(new AvailabilitySlot
        {
            StartTime = DateTime.UtcNow.Date.AddDays(2).AddHours(14),
            EndTime = DateTime.UtcNow.Date.AddDays(2).AddHours(19),
            SlotType = SlotType.Available
        });

        context.Technicians.Add(technician);
        await context.SaveChangesAsync();

        return technician.Id;
    }
}
