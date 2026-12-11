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

        CreateMap<Technician, TechnicianDashboardViewModel>()
            .ForMember(d => d.TechnicianId, opt => opt.MapFrom(s => s.Id))
            .ForMember(d => d.ServiceName, opt => opt.MapFrom(s => s.Service != null ? s.Service.NameAr : string.Empty))
            .ForMember(d => d.InspectionFee, opt => opt.MapFrom(s => s.Service != null ? s.Service.InspectionFee : 0m))
            .ForMember(d => d.WalletBalance, opt => opt.MapFrom(s => s.Wallet != null ? s.Wallet.Balance : 0m))
            .ForMember(d => d.ActiveViolationsCount, opt => opt.MapFrom(s => s.Violations.Count))
            .ForMember(d => d.IncomingBookings, opt => opt.Ignore())
            .ForMember(d => d.ActiveBookings, opt => opt.Ignore())
            .ForMember(d => d.RecentCompleted, opt => opt.Ignore());

        CreateMap<Technician, TechnicianProfileViewModel>()
            .ForMember(d => d.ServiceName, opt => opt.MapFrom(s => s.Service != null ? s.Service.NameAr : string.Empty))
            .ForMember(d => d.InspectionFee, opt => opt.MapFrom(s => s.Service != null ? s.Service.InspectionFee : 0m))
            .ForMember(d => d.Documents, opt => opt.MapFrom(s => s.Documents.OrderBy(doc => doc.DocumentType)))
            .ForMember(d => d.NewAreaGovernorate, opt => opt.Ignore())
            .ForMember(d => d.NewAreaDistrict, opt => opt.Ignore());

        CreateMap<TechnicianDocument, TechnicianDocumentViewModel>();

        CreateMap<Technician, TechnicianAccountStatusViewModel>()
            .ForMember(d => d.TechnicianId, opt => opt.MapFrom(s => s.Id))
            .ForMember(d => d.LateCancellationsCount, opt => opt.MapFrom(s => s.Violations.Count(v => v.OccurredAt >= DateTime.UtcNow.AddDays(-30))))
            .ForMember(d => d.Violations, opt => opt.MapFrom(s => s.Violations.Where(v => v.OccurredAt >= DateTime.UtcNow.AddDays(-30))));

        CreateMap<ServiceArea, ServiceAreaViewModel>();
        CreateMap<AvailabilitySlot, AvailabilitySlotViewModel>();

        CreateMap<Booking, BookingItemViewModel>()
            .ForMember(d => d.CustomerName, opt => opt.MapFrom(s => s.Customer != null ? s.Customer.FullName : string.Empty))
            .ForMember(d => d.CustomerPhone, opt => opt.MapFrom(s => s.Customer != null ? s.Customer.PhoneNumber : string.Empty))
            .ForMember(d => d.HasExtraCostPending, opt => opt.MapFrom(s => s.ExtraCostRequests.Any(e => e.Status == ExtraCostStatus.Pending)))
            .ForMember(d => d.TotalInvoiceAmount, opt => opt.MapFrom(s => s.Invoice != null ? s.Invoice.TotalAmount : (decimal?)null));

        CreateMap<Booking, BookingDetailsViewModel>()
            .ForMember(d => d.CustomerName, opt => opt.MapFrom(s => s.Customer != null ? s.Customer.FullName : string.Empty))
            .ForMember(d => d.CustomerPhone, opt => opt.MapFrom(s => s.Customer != null ? s.Customer.PhoneNumber : string.Empty));

        CreateMap<Booking, RequestExtraCostViewModel>()
            .ForMember(d => d.BookingId, opt => opt.MapFrom(s => s.Id))
            .ForMember(d => d.CustomerName, opt => opt.MapFrom(s => s.Customer != null ? s.Customer.FullName : string.Empty))
            .ForMember(d => d.Description, opt => opt.Ignore())
            .ForMember(d => d.Amount, opt => opt.Ignore())
            .ForMember(d => d.ImageUrl, opt => opt.Ignore());

        CreateMap<Booking, CancelBookingViewModel>()
            .ForMember(d => d.BookingId, opt => opt.MapFrom(s => s.Id))
            .ForMember(d => d.CustomerName, opt => opt.MapFrom(s => s.Customer != null ? s.Customer.FullName : string.Empty))
            .ForMember(d => d.ConfirmedDateTime, opt => opt.MapFrom(s => s.ConfirmedDateTime))
            .ForMember(d => d.IsLateCancellation, opt => opt.MapFrom(s => ((s.ConfirmedDateTime ?? s.PreferredDate ?? DateTime.UtcNow) - DateTime.UtcNow).TotalHours < 24))
            .ForMember(d => d.Reason, opt => opt.Ignore());

        CreateMap<Booking, IssueInvoiceViewModel>()
            .ForMember(d => d.BookingId, opt => opt.MapFrom(s => s.Id))
            .ForMember(d => d.CustomerName, opt => opt.MapFrom(s => s.Customer != null ? s.Customer.FullName : string.Empty))
            .ForMember(d => d.InspectionFee, opt => opt.MapFrom(s => s.DepositAmount))
            .ForMember(d => d.DepositPaid, opt => opt.MapFrom(s => s.DepositAmount))
            .ForMember(d => d.ExtraCostPaid, opt => opt.MapFrom(s => s.ExtraCostRequests.Where(e => e.Status == ExtraCostStatus.Paid).Sum(e => e.Amount)))
            .ForMember(d => d.RepairCost, opt => opt.Ignore())
            .ForMember(d => d.TechnicalNotes, opt => opt.Ignore())
            .ForMember(d => d.Items, opt => opt.Ignore());

        CreateMap<ExtraCostRequest, ExtraCostItemViewModel>();
        CreateMap<Invoice, InvoiceSummaryViewModel>();
        CreateMap<InvoiceItem, InvoiceItemDetailViewModel>();

        CreateMap<Review, ReviewItemViewModel>()
            .ForMember(d => d.CustomerName, opt => opt.MapFrom(s => s.Customer != null ? s.Customer.FullName : "عميل منصة"));

        CreateMap<Wallet, TechnicianWalletViewModel>()
            .ForMember(d => d.TotalEarnings, opt => opt.MapFrom(s => s.Transactions.Where(t => t.TransactionType == TransactionType.TechnicianEarning).Sum(t => t.Amount)))
            .ForMember(d => d.PendingWithdrawals, opt => opt.MapFrom(s => s.WithdrawalRequests.Where(w => w.Status == WithdrawalStatus.Pending).Sum(w => w.Amount)))
            .ForMember(d => d.Transactions, opt => opt.MapFrom(s => s.Transactions.OrderByDescending(t => t.CreatedAt)))
            .ForMember(d => d.Withdrawals, opt => opt.MapFrom(s => s.WithdrawalRequests.OrderByDescending(w => w.RequestedAt)))
            .ForMember(d => d.NewWithdrawalAmount, opt => opt.Ignore());

        CreateMap<FinancialTransaction, TransactionViewModel>();
        CreateMap<WithdrawalRequest, WithdrawalRequestViewModel>();

        CreateMap<Violation, ViolationViewModel>()
            .ForMember(d => d.OrderNumber, opt => opt.MapFrom(s => s.Booking != null ? s.Booking.OrderNumber : "-"));

        // =========================================================================
        // 2. ViewModel -> Entity (Command & Input Projections with Security Guards)
        // =========================================================================

        // Registration: Maps incoming data to a new Technician entity while respecting Domain defaults
        CreateMap<CreateTechnicianViewModel, Technician>()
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
        CreateMap<TechnicianProfileViewModel, Technician>()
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
        CreateMap<AddSlotInputViewModel, AvailabilitySlot>()
            .ForMember(d => d.Id, opt => opt.Ignore())
            .ForMember(d => d.TechnicianId, opt => opt.Ignore())
            .ForMember(d => d.Technician, opt => opt.Ignore())
            .ForMember(d => d.IsLocked, opt => opt.Ignore())
            .ForMember(d => d.LockedByCustomerId, opt => opt.Ignore())
            .ForMember(d => d.LockExpiresAt, opt => opt.Ignore());

        // Extra Cost Request Input
        CreateMap<RequestExtraCostViewModel, ExtraCostRequest>()
            .ForMember(d => d.Id, opt => opt.Ignore())
            .ForMember(d => d.Booking, opt => opt.Ignore())
            .ForMember(d => d.Status, opt => opt.MapFrom(_ => ExtraCostStatus.Pending))
            .ForMember(d => d.RequestedAt, opt => opt.MapFrom(_ => DateTime.UtcNow))
            .ForMember(d => d.RespondedAt, opt => opt.Ignore())
            .ForMember(d => d.PaidAt, opt => opt.Ignore());

        // Invoice Item Input
        CreateMap<InvoiceItemInputViewModel, InvoiceItem>()
            .ForMember(d => d.Id, opt => opt.Ignore())
            .ForMember(d => d.InvoiceId, opt => opt.Ignore())
            .ForMember(d => d.Invoice, opt => opt.Ignore())
            .ForMember(d => d.WarrantyRequests, opt => opt.Ignore());
    }
}
