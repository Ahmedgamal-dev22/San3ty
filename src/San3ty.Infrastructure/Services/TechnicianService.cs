using AutoMapper;
using Microsoft.EntityFrameworkCore;
using San3ty.Application.Interfaces;
using San3ty.Application.ViewModels.Technician;
using San3ty.Domain.Entities;
using San3ty.Domain.Enums;
using San3ty.Domain.Services;
using San3ty.Infrastructure.Data;

namespace San3ty.Infrastructure.Services;

public class TechnicianService(AppDbContext context, IMapper mapper) : ITechnicianService
{
    public async Task<TechnicianDashboardVm> GetDashboardAsync(int technicianId)
    {
        var tech = await context.Technicians
            .Include(t => t.Service)
            .Include(t => t.Wallet)
            .Include(t => t.Violations)
            .FirstOrDefaultAsync(t => t.Id == technicianId);

        if (tech == null) return new TechnicianDashboardVm();

        var vm = mapper.Map<TechnicianDashboardVm>(tech);

        var bookings = await context.Bookings
            .Include(b => b.Customer)
            .Include(b => b.ExtraCostRequests)
            .Include(b => b.Invoice)
            .Where(b => b.TechnicianId == technicianId)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();

        vm.IncomingBookings = mapper.Map<List<BookingItemVm>>(bookings.Where(b => b.Status == BookingStatus.Pending).Take(5));
        vm.ActiveBookings = mapper.Map<List<BookingItemVm>>(bookings.Where(b => b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.InProgress));
        vm.RecentCompleted = mapper.Map<List<BookingItemVm>>(bookings.Where(b => b.Status == BookingStatus.Completed).Take(5));

        return vm;
    }

    public async Task<List<BookingItemVm>> GetIncomingBookingsAsync(int technicianId)
    {
        var bookings = await context.Bookings
            .Include(b => b.Customer)
            .Include(b => b.ExtraCostRequests)
            .Include(b => b.Invoice)
            .Where(b => b.TechnicianId == technicianId && b.Status == BookingStatus.Pending)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();

        return mapper.Map<List<BookingItemVm>>(bookings);
    }

    public async Task<List<BookingItemVm>> GetActiveBookingsAsync(int technicianId)
    {
        var bookings = await context.Bookings
            .Include(b => b.Customer)
            .Include(b => b.ExtraCostRequests)
            .Include(b => b.Invoice)
            .Where(b => b.TechnicianId == technicianId && (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.InProgress))
            .OrderBy(b => b.ConfirmedDateTime ?? b.PreferredDate)
            .ToListAsync();

        return mapper.Map<List<BookingItemVm>>(bookings);
    }

    public async Task<List<BookingItemVm>> GetBookingHistoryAsync(int technicianId, BookingStatus? status = null)
    {
        var query = context.Bookings
            .Include(b => b.Customer)
            .Include(b => b.ExtraCostRequests)
            .Include(b => b.Invoice)
            .Where(b => b.TechnicianId == technicianId);

        if (status.HasValue)
        {
            query = query.Where(b => b.Status == status.Value);
        }

        var list = await query.OrderByDescending(b => b.CreatedAt).ToListAsync();
        return mapper.Map<List<BookingItemVm>>(list);
    }

    public async Task<BookingDetailsVm?> GetBookingDetailsAsync(int bookingId, int technicianId)
    {
        var booking = await context.Bookings
            .Include(b => b.Customer)
            .Include(b => b.ExtraCostRequests)
            .Include(b => b.Invoice)
                .ThenInclude(i => i!.Items)
            .Include(b => b.Review)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.TechnicianId == technicianId);

        return booking == null ? null : mapper.Map<BookingDetailsVm>(booking);
    }

    public async Task<bool> AcceptBookingAsync(int bookingId, int technicianId)
    {
        var booking = await context.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId && b.TechnicianId == technicianId);
        if (booking == null || !booking.CanTransitionTo(BookingStatus.Accepted)) return false;

        booking.Status = BookingStatus.Accepted;
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RejectBookingAsync(int bookingId, int technicianId, string reason)
    {
        var booking = await context.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId && b.TechnicianId == technicianId);
        if (booking == null || !booking.CanTransitionTo(BookingStatus.Rejected)) return false;

        booking.Status = BookingStatus.Rejected;
        booking.CancellationReason = reason;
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
        if (booking == null || !booking.CanTransitionTo(BookingStatus.InProgress)) return false;

        booking.Status = BookingStatus.InProgress;
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<RequestExtraCostVm?> GetExtraCostRequestFormAsync(int bookingId, int technicianId)
    {
        var booking = await context.Bookings
            .Include(b => b.Customer)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.TechnicianId == technicianId);

        if (booking == null) return null;

        return new RequestExtraCostVm
        {
            BookingId = booking.Id,
            OrderNumber = booking.OrderNumber,
            CustomerName = booking.Customer?.FullName ?? string.Empty
        };
    }

    public async Task<bool> RequestExtraCostAsync(RequestExtraCostVm model, int technicianId)
    {
        var booking = await context.Bookings.FirstOrDefaultAsync(b => b.Id == model.BookingId && b.TechnicianId == technicianId);
        if (booking == null || booking.Status != BookingStatus.InProgress) return false;

        var extra = new ExtraCostRequest
        {
            BookingId = model.BookingId,
            Description = model.Description,
            Amount = model.Amount,
            ImageUrl = model.ImageUrl,
            Status = ExtraCostStatus.Pending,
            RequestedAt = DateTime.UtcNow
        };

        context.ExtraCostRequests.Add(extra);
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<IssueInvoiceVm?> GetIssueInvoiceFormAsync(int bookingId, int technicianId)
    {
        var booking = await context.Bookings
            .Include(b => b.Customer)
            .Include(b => b.Service)
            .Include(b => b.ExtraCostRequests)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.TechnicianId == technicianId);

        if (booking == null) return null;

        var extraCostPaid = booking.ExtraCostRequests
            .Where(e => e.Status == ExtraCostStatus.Paid)
            .Sum(e => e.Amount);

        return new IssueInvoiceVm
        {
            BookingId = booking.Id,
            OrderNumber = booking.OrderNumber,
            CustomerName = booking.Customer?.FullName ?? string.Empty,
            InspectionFee = booking.DepositAmount,
            DepositPaid = booking.DepositAmount,
            ExtraCostPaid = extraCostPaid,
            RepairCost = 0
        };
    }

    public async Task<bool> IssueInvoiceAsync(IssueInvoiceVm model, int technicianId)
    {
        var booking = await context.Bookings
            .Include(b => b.ExtraCostRequests)
            .Include(b => b.Invoice)
            .FirstOrDefaultAsync(b => b.Id == model.BookingId && b.TechnicianId == technicianId);

        if (booking == null || booking.Invoice != null) return false;

        var invoice = new Invoice
        {
            BookingId = model.BookingId,
            InspectionFee = model.InspectionFee,
            RepairCost = model.RepairCost,
            DepositPaid = model.DepositPaid,
            ExtraCostPaid = model.ExtraCostPaid,
            CommissionRate = 0.15m,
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
            invoice.Items.Add(new InvoiceItem
            {
                ItemType = item.ItemType,
                Description = item.Description,
                Amount = item.Amount
            });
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
        context.Invoices.Add(invoice);
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<CancelBookingVm?> GetCancelBookingFormAsync(int bookingId, int technicianId)
    {
        var booking = await context.Bookings
            .Include(b => b.Customer)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.TechnicianId == technicianId);

        if (booking == null) return null;

        var appointmentTime = booking.ConfirmedDateTime ?? booking.PreferredDate ?? DateTime.UtcNow;
        var isLate = (appointmentTime - DateTime.UtcNow).TotalHours < 24;

        return new CancelBookingVm
        {
            BookingId = booking.Id,
            OrderNumber = booking.OrderNumber,
            CustomerName = booking.Customer?.FullName ?? string.Empty,
            ConfirmedDateTime = booking.ConfirmedDateTime,
            IsLateCancellation = isLate
        };
    }

    public async Task<bool> CancelBookingAsync(CancelBookingVm model, int technicianId)
    {
        var booking = await context.Bookings.FirstOrDefaultAsync(b => b.Id == model.BookingId && b.TechnicianId == technicianId);
        if (booking == null || !booking.CanTransitionTo(BookingStatus.Cancelled)) return false;

        var appointmentTime = booking.ConfirmedDateTime ?? booking.PreferredDate ?? DateTime.UtcNow;
        var calc = CancellationPolicy.Calculate(CancelledBy.Technician, booking.DepositAmount, appointmentTime, DateTime.UtcNow);

        booking.Status = BookingStatus.Cancelled;
        booking.CancelledBy = CancelledBy.Technician;
        booking.CancellationReason = model.Reason;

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
                var tech = await context.Technicians.FindAsync(technicianId);
                if (tech != null)
                {
                    tech.AccountStatus = AccountStatus.Suspended;
                }
            }
        }

        await context.SaveChangesAsync();
        return true;
    }

    public async Task<TechnicianCalendarVm> GetCalendarAsync(int technicianId)
    {
        var slots = await context.AvailabilitySlots
            .Where(s => s.TechnicianId == technicianId)
            .OrderBy(s => s.StartTime)
            .ToListAsync();

        return new TechnicianCalendarVm
        {
            TechnicianId = technicianId,
            Slots = mapper.Map<List<AvailabilitySlotVm>>(slots)
        };
    }

    public async Task<bool> AddSlotAsync(int technicianId, AddSlotInputVm model)
    {
        var slot = new AvailabilitySlot
        {
            TechnicianId = technicianId,
            StartTime = model.StartTime,
            EndTime = model.EndTime,
            SlotType = model.SlotType,
            Reason = model.Reason
        };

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

    public async Task<TechnicianWalletVm> GetWalletAsync(int technicianId)
    {
        var wallet = await context.Wallets
            .Include(w => w.Transactions)
            .Include(w => w.WithdrawalRequests)
            .FirstOrDefaultAsync(w => w.TechnicianId == technicianId);

        if (wallet == null) return new TechnicianWalletVm();

        var totalEarnings = wallet.Transactions
            .Where(t => t.TransactionType == TransactionType.TechnicianEarning)
            .Sum(t => t.Amount);

        var pendingWithdrawals = wallet.WithdrawalRequests
            .Where(w => w.Status == WithdrawalStatus.Pending)
            .Sum(w => w.Amount);

        return new TechnicianWalletVm
        {
            Balance = wallet.Balance,
            TotalEarnings = totalEarnings,
            PendingWithdrawals = pendingWithdrawals,
            Transactions = mapper.Map<List<TransactionVm>>(wallet.Transactions.OrderByDescending(t => t.CreatedAt)),
            Withdrawals = mapper.Map<List<WithdrawalRequestVm>>(wallet.WithdrawalRequests.OrderByDescending(w => w.RequestedAt))
        };
    }

    public async Task<bool> RequestWithdrawalAsync(int technicianId, decimal amount)
    {
        var wallet = await context.Wallets.FirstOrDefaultAsync(w => w.TechnicianId == technicianId);
        if (wallet == null || wallet.Balance < amount || amount < 100) return false;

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

    public async Task<TechnicianReviewsVm> GetReviewsAsync(int technicianId)
    {
        var tech = await context.Technicians.FindAsync(technicianId);
        var reviews = await context.Reviews
            .Include(r => r.Customer)
            .Where(r => r.TechnicianId == technicianId && !r.IsHidden)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        return new TechnicianReviewsVm
        {
            AverageRating = tech?.AverageRating ?? 0m,
            TotalReviews = reviews.Count,
            Reviews = mapper.Map<List<ReviewItemVm>>(reviews)
        };
    }

    public async Task<TechnicianProfileVm> GetProfileAsync(int technicianId)
    {
        var tech = await context.Technicians
            .Include(t => t.Service)
            .Include(t => t.ServiceAreas)
            .FirstOrDefaultAsync(t => t.Id == technicianId);

        if (tech == null) return new TechnicianProfileVm();

        var vm = mapper.Map<TechnicianProfileVm>(tech);
        vm.ServiceAreas = mapper.Map<List<ServiceAreaVm>>(tech.ServiceAreas);
        return vm;
    }

    public async Task<bool> UpdateProfileAsync(TechnicianProfileVm model, int technicianId)
    {
        var tech = await context.Technicians.FindAsync(technicianId);
        if (tech == null) return false;

        tech.FullName = model.FullName;
        tech.PhoneNumber = model.PhoneNumber;
        tech.Email = model.Email;
        tech.YearsOfExperience = model.YearsOfExperience;
        tech.Bio = model.Bio;
        if (!string.IsNullOrWhiteSpace(model.ProfilePhotoUrl))
        {
            tech.ProfilePhotoUrl = model.ProfilePhotoUrl;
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

    public async Task<TechnicianAccountStatusVm> GetAccountStatusAsync(int technicianId)
    {
        var tech = await context.Technicians
            .Include(t => t.Violations)
                .ThenInclude(v => v.Booking)
            .FirstOrDefaultAsync(t => t.Id == technicianId);

        if (tech == null) return new TechnicianAccountStatusVm();

        var thirtyDaysAgo = DateTime.UtcNow.AddDays(-30);
        var recentViolations = tech.Violations.Where(v => v.OccurredAt >= thirtyDaysAgo).ToList();

        return new TechnicianAccountStatusVm
        {
            TechnicianId = tech.Id,
            FullName = tech.FullName,
            AccountStatus = tech.AccountStatus,
            VerificationStatus = tech.VerificationStatus,
            LateCancellationsCount = recentViolations.Count,
            Violations = mapper.Map<List<ViolationVm>>(recentViolations)
        };
    }

    public async Task<List<Technician>> GetAllMockTechniciansAsync()
    {
        return await context.Technicians
            .Include(t => t.Service)
            .ToListAsync();
    }

    public async Task<List<Service>> GetAllServicesAsync()
    {
        return await context.Services.OrderBy(s => s.Id).ToListAsync();
    }

    public async Task<int> CreateTechnicianAsync(CreateTechnicianVm model)
    {
        var service = await context.Services.FindAsync(model.ServiceId);
        if (service == null) return 0;

        var technician = new Technician
        {
            FullName = model.FullName,
            PhoneNumber = model.PhoneNumber,
            Email = model.Email,
            PasswordHash = "HashedPassword123",
            ServiceId = model.ServiceId,
            YearsOfExperience = model.YearsOfExperience,
            Bio = model.Bio,
            ProfilePhotoUrl = string.IsNullOrWhiteSpace(model.ProfilePhotoUrl)
                ? "https://images.unsplash.com/photo-1540569014015-19a7be504e3a?w=400&auto=format&fit=crop&q=80"
                : model.ProfilePhotoUrl,
            AverageRating = 5.0m,
            AccountStatus = AccountStatus.Active,
            VerificationStatus = VerificationStatus.Verified,
            IsEmailVerified = true,
            CreatedAt = DateTime.UtcNow
        };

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
