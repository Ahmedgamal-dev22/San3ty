using AutoMapper;
using San3ty.Application.ViewModels.Technician;
using San3ty.Domain.Entities.Models;
using San3ty.Domain.Enums;

namespace San3ty.Application.Mapping;

/// <summary>
/// AutoMapper profile for the Technician module.
/// Follows Clean Architecture and strict Over-Posting prevention standards.
/// </summary>
public class TechnicianMappingProfile : Profile
{
    public TechnicianMappingProfile()
    {
        // =========================================================================
        // 1. Entity -> ViewModel (Read & Display Projections)
        // =========================================================================

        CreateMap<Technician, TechnicianDashboardVm>()
            .ForMember(d => d.TechnicianId, opt => opt.MapFrom(s => s.Id))
            .ForMember(d => d.ServiceName, opt => opt.MapFrom(s => s.Service != null ? s.Service.NameAr : string.Empty))
            .ForMember(d => d.InspectionFee, opt => opt.MapFrom(s => s.Service != null ? s.Service.InspectionFee : 0m))
            .ForMember(d => d.WalletBalance, opt => opt.MapFrom(s => s.Wallet != null ? s.Wallet.Balance : 0m))
            .ForMember(d => d.ActiveViolationsCount, opt => opt.MapFrom(s => s.Violations.Count))
            .ForMember(d => d.IncomingBookings, opt => opt.Ignore())
            .ForMember(d => d.ActiveBookings, opt => opt.Ignore())
            .ForMember(d => d.RecentCompleted, opt => opt.Ignore());

        CreateMap<Technician, TechnicianProfileVm>()
            .ForMember(d => d.ServiceName, opt => opt.MapFrom(s => s.Service != null ? s.Service.NameAr : string.Empty))
            .ForMember(d => d.InspectionFee, opt => opt.MapFrom(s => s.Service != null ? s.Service.InspectionFee : 0m))
            .ForMember(d => d.NewAreaGovernorate, opt => opt.Ignore())
            .ForMember(d => d.NewAreaDistrict, opt => opt.Ignore());

        CreateMap<Technician, TechnicianAccountStatusVm>()
            .ForMember(d => d.TechnicianId, opt => opt.MapFrom(s => s.Id))
            .ForMember(d => d.LateCancellationsCount, opt => opt.MapFrom(s => s.Violations.Count(v => v.OccurredAt >= DateTime.UtcNow.AddDays(-30))))
            .ForMember(d => d.Violations, opt => opt.MapFrom(s => s.Violations.Where(v => v.OccurredAt >= DateTime.UtcNow.AddDays(-30))));

        CreateMap<ServiceArea, ServiceAreaVm>();
        CreateMap<AvailabilitySlot, AvailabilitySlotVm>();

        CreateMap<Booking, BookingItemVm>()
            .ForMember(d => d.CustomerName, opt => opt.MapFrom(s => s.Customer != null ? s.Customer.FullName : string.Empty))
            .ForMember(d => d.CustomerPhone, opt => opt.MapFrom(s => s.Customer != null ? s.Customer.PhoneNumber : string.Empty))
            .ForMember(d => d.HasExtraCostPending, opt => opt.MapFrom(s => s.ExtraCostRequests.Any(e => e.Status == ExtraCostStatus.Pending)))
            .ForMember(d => d.TotalInvoiceAmount, opt => opt.MapFrom(s => s.Invoice != null ? s.Invoice.TotalAmount : (decimal?)null));

        CreateMap<Booking, BookingDetailsVm>()
            .ForMember(d => d.CustomerName, opt => opt.MapFrom(s => s.Customer != null ? s.Customer.FullName : string.Empty))
            .ForMember(d => d.CustomerPhone, opt => opt.MapFrom(s => s.Customer != null ? s.Customer.PhoneNumber : string.Empty));

        CreateMap<Booking, RequestExtraCostVm>()
            .ForMember(d => d.BookingId, opt => opt.MapFrom(s => s.Id))
            .ForMember(d => d.CustomerName, opt => opt.MapFrom(s => s.Customer != null ? s.Customer.FullName : string.Empty))
            .ForMember(d => d.Description, opt => opt.Ignore())
            .ForMember(d => d.Amount, opt => opt.Ignore())
            .ForMember(d => d.ImageUrl, opt => opt.Ignore());

        CreateMap<Booking, CancelBookingVm>()
            .ForMember(d => d.BookingId, opt => opt.MapFrom(s => s.Id))
            .ForMember(d => d.CustomerName, opt => opt.MapFrom(s => s.Customer != null ? s.Customer.FullName : string.Empty))
            .ForMember(d => d.ConfirmedDateTime, opt => opt.MapFrom(s => s.ConfirmedDateTime))
            .ForMember(d => d.IsLateCancellation, opt => opt.MapFrom(s => ((s.ConfirmedDateTime ?? s.PreferredDate ?? DateTime.UtcNow) - DateTime.UtcNow).TotalHours < 24))
            .ForMember(d => d.Reason, opt => opt.Ignore());

        CreateMap<Booking, IssueInvoiceVm>()
            .ForMember(d => d.BookingId, opt => opt.MapFrom(s => s.Id))
            .ForMember(d => d.CustomerName, opt => opt.MapFrom(s => s.Customer != null ? s.Customer.FullName : string.Empty))
            .ForMember(d => d.InspectionFee, opt => opt.MapFrom(s => s.DepositAmount))
            .ForMember(d => d.DepositPaid, opt => opt.MapFrom(s => s.DepositAmount))
            .ForMember(d => d.ExtraCostPaid, opt => opt.MapFrom(s => s.ExtraCostRequests.Where(e => e.Status == ExtraCostStatus.Paid).Sum(e => e.Amount)))
            .ForMember(d => d.RepairCost, opt => opt.Ignore())
            .ForMember(d => d.TechnicalNotes, opt => opt.Ignore())
            .ForMember(d => d.Items, opt => opt.Ignore());

        CreateMap<ExtraCostRequest, ExtraCostItemVm>();
        CreateMap<Invoice, InvoiceSummaryVm>();
        CreateMap<InvoiceItem, InvoiceItemDetailVm>();

        CreateMap<Review, ReviewItemVm>()
            .ForMember(d => d.CustomerName, opt => opt.MapFrom(s => s.Customer != null ? s.Customer.FullName : "عميل منصة"));

        CreateMap<Wallet, TechnicianWalletVm>()
            .ForMember(d => d.TotalEarnings, opt => opt.MapFrom(s => s.Transactions.Where(t => t.TransactionType == TransactionType.TechnicianEarning).Sum(t => t.Amount)))
            .ForMember(d => d.PendingWithdrawals, opt => opt.MapFrom(s => s.WithdrawalRequests.Where(w => w.Status == WithdrawalStatus.Pending).Sum(w => w.Amount)))
            .ForMember(d => d.Transactions, opt => opt.MapFrom(s => s.Transactions.OrderByDescending(t => t.CreatedAt)))
            .ForMember(d => d.Withdrawals, opt => opt.MapFrom(s => s.WithdrawalRequests.OrderByDescending(w => w.RequestedAt)))
            .ForMember(d => d.NewWithdrawalAmount, opt => opt.Ignore());

        CreateMap<FinancialTransaction, TransactionVm>();
        CreateMap<WithdrawalRequest, WithdrawalRequestVm>();

        CreateMap<Violation, ViolationVm>()
            .ForMember(d => d.OrderNumber, opt => opt.MapFrom(s => s.Booking != null ? s.Booking.OrderNumber : "-"));

        // =========================================================================
        // 2. ViewModel -> Entity (Command & Input Projections with Security Guards)
        // =========================================================================

        // Registration: Maps incoming data to a new Technician entity while respecting Domain defaults
        CreateMap<CreateTechnicianVm, Technician>()
            .ForMember(d => d.Id, opt => opt.Ignore())
            .ForMember(d => d.PasswordHash, opt => opt.Ignore())
            .ForMember(d => d.ProfilePhotoUrl, opt => opt.MapFrom(s =>
                string.IsNullOrWhiteSpace(s.ProfilePhotoUrl)
                    ? "https://images.unsplash.com/photo-1540569014015-19a7be504e3a?w=400&auto=format&fit=crop&q=80"
                    : s.ProfilePhotoUrl))
            .ForMember(d => d.AverageRating, opt => opt.Ignore())
            .ForMember(d => d.AccountStatus, opt => opt.Ignore())
            .ForMember(d => d.VerificationStatus, opt => opt.Ignore())
            .ForMember(d => d.IsEmailVerified, opt => opt.Ignore())
            .ForMember(d => d.CreatedAt, opt => opt.MapFrom(_ => DateTime.UtcNow))
            .ForMember(d => d.EmailVerifiedAt, opt => opt.Ignore())
            .ForMember(d => d.PreferredLanguage, opt => opt.MapFrom(_ => "ar"))
            .ForMember(d => d.Service, opt => opt.Ignore())
            .ForMember(d => d.Wallet, opt => opt.Ignore())
            .ForMember(d => d.Documents, opt => opt.Ignore())
            .ForMember(d => d.ServiceAreas, opt => opt.Ignore())
            .ForMember(d => d.AvailabilitySlots, opt => opt.Ignore())
            .ForMember(d => d.Violations, opt => opt.Ignore())
            .ForMember(d => d.Bookings, opt => opt.Ignore())
            .ForMember(d => d.Reviews, opt => opt.Ignore())
            .ForMember(d => d.Notifications, opt => opt.Ignore())
            .ForMember(d => d.OtpVerifications, opt => opt.Ignore());

        // Profile Update: Strictly guards sensitive properties against over-posting
        CreateMap<TechnicianProfileVm, Technician>()
            .ForMember(d => d.Id, opt => opt.Ignore())
            .ForMember(d => d.AccountStatus, opt => opt.Ignore())
            .ForMember(d => d.VerificationStatus, opt => opt.Ignore())
            .ForMember(d => d.AverageRating, opt => opt.Ignore())
            .ForMember(d => d.PasswordHash, opt => opt.Ignore())
            .ForMember(d => d.ServiceId, opt => opt.Ignore())
            .ForMember(d => d.Service, opt => opt.Ignore())
            .ForMember(d => d.Wallet, opt => opt.Ignore())
            .ForMember(d => d.Documents, opt => opt.Ignore())
            .ForMember(d => d.ServiceAreas, opt => opt.Ignore())
            .ForMember(d => d.AvailabilitySlots, opt => opt.Ignore())
            .ForMember(d => d.Violations, opt => opt.Ignore())
            .ForMember(d => d.Bookings, opt => opt.Ignore())
            .ForMember(d => d.Reviews, opt => opt.Ignore())
            .ForMember(d => d.Notifications, opt => opt.Ignore())
            .ForMember(d => d.OtpVerifications, opt => opt.Ignore())
            .ForMember(d => d.CreatedAt, opt => opt.Ignore())
            .ForMember(d => d.IsEmailVerified, opt => opt.Ignore())
            .ForMember(d => d.EmailVerifiedAt, opt => opt.Ignore())
            .ForMember(d => d.PreferredLanguage, opt => opt.Ignore())
            .ForMember(d => d.ProfilePhotoUrl, opt => opt.Condition(s => !string.IsNullOrWhiteSpace(s.ProfilePhotoUrl)));

        // Availability Slot Input
        CreateMap<AddSlotInputVm, AvailabilitySlot>()
            .ForMember(d => d.Id, opt => opt.Ignore())
            .ForMember(d => d.TechnicianId, opt => opt.Ignore())
            .ForMember(d => d.Technician, opt => opt.Ignore())
            .ForMember(d => d.IsLocked, opt => opt.Ignore())
            .ForMember(d => d.LockedByCustomerId, opt => opt.Ignore())
            .ForMember(d => d.LockExpiresAt, opt => opt.Ignore());

        // Extra Cost Request Input
        CreateMap<RequestExtraCostVm, ExtraCostRequest>()
            .ForMember(d => d.Id, opt => opt.Ignore())
            .ForMember(d => d.Booking, opt => opt.Ignore())
            .ForMember(d => d.Status, opt => opt.MapFrom(_ => ExtraCostStatus.Pending))
            .ForMember(d => d.RequestedAt, opt => opt.MapFrom(_ => DateTime.UtcNow))
            .ForMember(d => d.RespondedAt, opt => opt.Ignore())
            .ForMember(d => d.PaidAt, opt => opt.Ignore());

        // Invoice Item Input
        CreateMap<InvoiceItemInputVm, InvoiceItem>()
            .ForMember(d => d.Id, opt => opt.Ignore())
            .ForMember(d => d.InvoiceId, opt => opt.Ignore())
            .ForMember(d => d.Invoice, opt => opt.Ignore())
            .ForMember(d => d.WarrantyRequests, opt => opt.Ignore());
    }
}
