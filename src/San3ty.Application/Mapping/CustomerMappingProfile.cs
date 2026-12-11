using AutoMapper;
using San3ty.Application.ViewModels.Customer;
using San3ty.Domain.Entities.Models;
using San3ty.Domain.Enums;

namespace San3ty.Application.Mapping;

/// <summary>
/// AutoMapper profile for the Customer Module.
/// Follows Clean Architecture, strict over-posting prevention, and isolated projections.
/// </summary>
public class CustomerMappingProfile : Profile
{
    public CustomerMappingProfile()
    {
        // =========================================================================
        // 1. Catalog & Search Mappings
        // =========================================================================
        CreateMap<Service, ServiceCardViewModel>()
            .ForMember(d => d.AvailableTechniciansCount, opt => opt.MapFrom(s => s.Technicians.Count(t => t.VerificationStatus == VerificationStatus.Verified && t.AccountStatus == AccountStatus.Active)));

        CreateMap<Technician, FeaturedTechnicianViewModel>()
            .ForMember(d => d.TechnicianId, opt => opt.MapFrom(s => s.Id))
            .ForMember(d => d.ServiceName, opt => opt.MapFrom(s => s.Service != null ? s.Service.NameAr : string.Empty))
            .ForMember(d => d.InspectionFee, opt => opt.MapFrom(s => s.Service != null ? s.Service.InspectionFee : 0m))
            .ForMember(d => d.IsVerified, opt => opt.MapFrom(s => s.VerificationStatus == VerificationStatus.Verified))
            .ForMember(d => d.PrimaryGovernorate, opt => opt.MapFrom(s => s.ServiceAreas.FirstOrDefault() != null ? s.ServiceAreas.First().Governorate : "القاهرة"))
            .ForMember(d => d.PrimaryDistrict, opt => opt.MapFrom(s => s.ServiceAreas.FirstOrDefault() != null ? s.ServiceAreas.First().District : "مدينة نصر"));

        CreateMap<Technician, TechnicianSearchResultViewModel>()
            .ForMember(d => d.TechnicianId, opt => opt.MapFrom(s => s.Id))
            .ForMember(d => d.ServiceName, opt => opt.MapFrom(s => s.Service != null ? s.Service.NameAr : string.Empty))
            .ForMember(d => d.InspectionFee, opt => opt.MapFrom(s => s.Service != null ? s.Service.InspectionFee : 0m))
            .ForMember(d => d.IsVerified, opt => opt.MapFrom(s => s.VerificationStatus == VerificationStatus.Verified))
            .ForMember(d => d.ReviewsCount, opt => opt.MapFrom(s => s.Reviews.Count(r => !r.IsHidden)))
            .ForMember(d => d.CoverageAreas, opt => opt.MapFrom(s => s.ServiceAreas.Select(a => $"{a.Governorate} - {a.District}").ToList()))
            .ForMember(d => d.IsAvailableToday, opt => opt.MapFrom(s => s.AvailabilitySlots.Any(slot => slot.StartTime.Date == DateTime.UtcNow.Date && slot.SlotType == SlotType.Available && !slot.IsLocked)));

        CreateMap<Technician, CustomerPublicTechProfileViewModel>()
            .ForMember(d => d.TechnicianId, opt => opt.MapFrom(s => s.Id))
            .ForMember(d => d.ServiceName, opt => opt.MapFrom(s => s.Service != null ? s.Service.NameAr : string.Empty))
            .ForMember(d => d.InspectionFee, opt => opt.MapFrom(s => s.Service != null ? s.Service.InspectionFee : 0m))
            .ForMember(d => d.IsVerified, opt => opt.MapFrom(s => s.VerificationStatus == VerificationStatus.Verified))
            .ForMember(d => d.CoverageAreas, opt => opt.MapFrom(s => s.ServiceAreas.Select(a => $"{a.Governorate} - {a.District}").ToList()))
            .ForMember(d => d.VerifiedReviews, opt => opt.MapFrom(s => s.Reviews.Where(r => !r.IsHidden)))
            .ForMember(d => d.PortfolioPhotos, opt => opt.MapFrom(s => s.Documents.Where(d => d.DocumentType == DocumentType.PersonalPhoto).Select(d => d.FileUrl).ToList()));

        CreateMap<Review, CustomerTechReviewItemViewModel>()
            .ForMember(d => d.CustomerName, opt => opt.MapFrom(s => s.Customer != null ? s.Customer.FullName : "عميل منصة"));

        // =========================================================================
        // 2. Booking Mappings
        // =========================================================================
        CreateMap<Booking, CustomerBookingItemViewModel>()
            .ForMember(d => d.BookingId, opt => opt.MapFrom(s => s.Id))
            .ForMember(d => d.TechnicianName, opt => opt.MapFrom(s => s.Technician != null ? s.Technician.FullName : string.Empty))
            .ForMember(d => d.ServiceName, opt => opt.MapFrom(s => s.Technician != null && s.Technician.Service != null ? s.Technician.Service.NameAr : string.Empty))
            .ForMember(d => d.ScheduledDateTime, opt => opt.MapFrom(s => s.ConfirmedDateTime ?? s.PreferredDate))
            .ForMember(d => d.TotalPaid, opt => opt.MapFrom(s => s.Invoice != null ? s.Invoice.TotalAmount : s.DepositAmount))
            .ForMember(d => d.HasInvoice, opt => opt.MapFrom(s => s.Invoice != null))
            .ForMember(d => d.InvoiceId, opt => opt.MapFrom(s => s.Invoice != null ? s.Invoice.Id : (int?)null))
            .ForMember(d => d.CanRequestWarranty, opt => opt.MapFrom(s => s.IsWarrantyActive(DateTime.UtcNow)))
            .ForMember(d => d.CanReview, opt => opt.MapFrom(s => s.Status == BookingStatus.Completed && s.Review == null));

        CreateMap<Booking, BookingTrackingViewModel>()
            .ForMember(d => d.BookingId, opt => opt.MapFrom(s => s.Id))
            .ForMember(d => d.TechnicianName, opt => opt.MapFrom(s => s.Technician != null ? s.Technician.FullName : string.Empty))
            .ForMember(d => d.TechnicianPhone, opt => opt.MapFrom(s => s.Technician != null ? s.Technician.PhoneNumber : string.Empty))
            .ForMember(d => d.ServiceName, opt => opt.MapFrom(s => s.Technician != null && s.Technician.Service != null ? s.Technician.Service.NameAr : string.Empty))
            .ForMember(d => d.ScheduledDateTime, opt => opt.MapFrom(s => s.ConfirmedDateTime ?? s.PreferredDate))
            .ForMember(d => d.DepositPaid, opt => opt.MapFrom(s => s.DepositAmount))
            .ForMember(d => d.HasPendingExtraCost, opt => opt.MapFrom(s => s.ExtraCostRequests.Any(e => e.Status == ExtraCostStatus.Pending)))
            .ForMember(d => d.PendingExtraCostAmount, opt => opt.MapFrom(s => s.ExtraCostRequests.Where(e => e.Status == ExtraCostStatus.Pending).Select(e => (decimal?)e.Amount).FirstOrDefault()))
            .ForMember(d => d.HasInvoiceIssued, opt => opt.MapFrom(s => s.Invoice != null))
            .ForMember(d => d.InvoiceTotalAmount, opt => opt.MapFrom(s => s.Invoice != null ? s.Invoice.TotalAmount : (decimal?)null))
            .ForMember(d => d.CanCancel, opt => opt.MapFrom(s => s.Status == BookingStatus.Pending || s.Status == BookingStatus.Accepted || s.Status == BookingStatus.Rescheduled || s.Status == BookingStatus.Confirmed));

        // =========================================================================
        // 3. Invoice & Extra Cost Mappings
        // =========================================================================
        CreateMap<Invoice, CustomerInvoiceViewModel>()
            .ForMember(d => d.InvoiceId, opt => opt.MapFrom(s => s.Id))
            .ForMember(d => d.BookingId, opt => opt.MapFrom(s => s.BookingId))
            .ForMember(d => d.OrderNumber, opt => opt.MapFrom(s => s.Booking != null ? s.Booking.OrderNumber : string.Empty))
            .ForMember(d => d.TechnicianName, opt => opt.MapFrom(s => s.Booking != null && s.Booking.Technician != null ? s.Booking.Technician.FullName : string.Empty))
            .ForMember(d => d.ServiceName, opt => opt.MapFrom(s => s.Booking != null && s.Booking.Technician != null && s.Booking.Technician.Service != null ? s.Booking.Technician.Service.NameAr : string.Empty))
            .ForMember(d => d.DepositPaid, opt => opt.MapFrom(s => s.Booking != null ? s.Booking.DepositAmount : 0m))
            .ForMember(d => d.ExtraCostPaid, opt => opt.MapFrom(s => s.Booking != null ? s.Booking.ExtraCostRequests.Where(e => e.Status == ExtraCostStatus.Paid).Sum(e => e.Amount) : 0m))
            .ForMember(d => d.RemainingBalance, opt => opt.MapFrom(s => s.TotalAmount - (s.Booking != null ? s.Booking.DepositAmount : 0m) - (s.Booking != null ? s.Booking.ExtraCostRequests.Where(e => e.Status == ExtraCostStatus.Paid).Sum(e => e.Amount) : 0m)))
            .ForMember(d => d.IsWarrantyEligible, opt => opt.MapFrom(s => s.PaymentStatus == InvoicePaymentStatus.Paid && (DateTime.UtcNow - (s.Booking != null && s.Booking.CompletedAt.HasValue ? s.Booking.CompletedAt.Value : s.IssuedAt)).TotalDays <= 7))
            .ForMember(d => d.Items, opt => opt.MapFrom(s => s.Items))
            .ForMember(d => d.Latitude, opt => opt.MapFrom(s => s.Booking != null ? s.Booking.Latitude : null))
            .ForMember(d => d.Longitude, opt => opt.MapFrom(s => s.Booking != null ? s.Booking.Longitude : null));

        CreateMap<InvoiceItem, CustomerInvoiceItemViewModel>()
            .ForMember(d => d.UnitPrice, opt => opt.MapFrom(s => s.Amount))
            .ForMember(d => d.Quantity, opt => opt.MapFrom(s => 1))
            .ForMember(d => d.TotalPrice, opt => opt.MapFrom(s => s.Amount));

        CreateMap<ExtraCostRequest, ReviewExtraCostViewModel>()
            .ForMember(d => d.ExtraCostId, opt => opt.MapFrom(s => s.Id))
            .ForMember(d => d.OrderNumber, opt => opt.MapFrom(s => s.Booking != null ? s.Booking.OrderNumber : string.Empty))
            .ForMember(d => d.TechnicianName, opt => opt.MapFrom(s => s.Booking != null && s.Booking.Technician != null ? s.Booking.Technician.FullName : string.Empty));

        // =========================================================================
        // 4. Customer Profile Mappings
        // =========================================================================
        CreateMap<San3ty.Domain.Entities.Models.Customer, CustomerProfileViewModel>()
            .ForMember(d => d.CustomerId, opt => opt.MapFrom(s => s.Id))
            .ForMember(d => d.SavedAddresses, opt => opt.MapFrom(s => new List<CustomerAddressViewModel>
            {
                new()
                {
                    Title = "المنزل الرئيسي",
                    Governorate = s.Governorate,
                    District = s.District,
                    StreetDetails = s.AddressDetails,
                    IsDefault = true
                }
            }));
    }
}
