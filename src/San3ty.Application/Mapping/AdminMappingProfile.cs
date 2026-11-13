using AutoMapper;
using San3ty.Application.ViewModels.Admin;
using San3ty.Domain.Entities.Models;

namespace San3ty.Application.Mapping;

/// <summary>
/// AutoMapper profile for the Admin Module.
/// Follows Clean Architecture, strict over-posting prevention, and isolated projections.
/// </summary>
public class AdminMappingProfile : Profile
{
    public AdminMappingProfile()
    {
        // =========================================================================
        // 1. Technician Mappings
        // =========================================================================
        CreateMap<Technician, AdminTechnicianItemViewModel>()
            .ForMember(d => d.TechnicianId, opt => opt.MapFrom(s => s.Id))
            .ForMember(d => d.ServiceName, opt => opt.MapFrom(s => s.Service != null ? s.Service.NameAr : string.Empty))
            .ForMember(d => d.DocumentsCount, opt => opt.MapFrom(s => s.Documents.Count));

        CreateMap<Technician, TechnicianVerificationDetailsViewModel>()
            .ForMember(d => d.TechnicianId, opt => opt.MapFrom(s => s.Id))
            .ForMember(d => d.ServiceName, opt => opt.MapFrom(s => s.Service != null ? s.Service.NameAr : string.Empty))
            .ForMember(d => d.ViolationsCount, opt => opt.MapFrom(s => s.Violations.Count))
            .ForMember(d => d.Documents, opt => opt.MapFrom(s => s.Documents))
            .ForMember(d => d.ServiceAreas, opt => opt.MapFrom(s => s.ServiceAreas.Select(a => $"{a.Governorate} - {a.District}").ToList()));

        CreateMap<TechnicianDocument, TechnicianDocItemViewModel>();

        // =========================================================================
        // 2. Complaint Mappings
        // =========================================================================
        CreateMap<Complaint, AdminComplaintItemViewModel>()
            .ForMember(d => d.OrderNumber, opt => opt.MapFrom(s => s.Booking != null ? s.Booking.OrderNumber : string.Empty))
            .ForMember(d => d.CustomerName, opt => opt.MapFrom(s => s.Customer != null ? s.Customer.FullName : string.Empty))
            .ForMember(d => d.CustomerPhone, opt => opt.MapFrom(s => s.Customer != null ? s.Customer.PhoneNumber : string.Empty))
            .ForMember(d => d.TechnicianName, opt => opt.MapFrom(s => s.Technician != null ? s.Technician.FullName : string.Empty))
            .ForMember(d => d.TechnicianPhone, opt => opt.MapFrom(s => s.Technician != null ? s.Technician.PhoneNumber : string.Empty));

        // =========================================================================
        // 3. Financial & Withdrawal Mappings
        // =========================================================================
        CreateMap<WithdrawalRequest, AdminWithdrawalItemViewModel>()
            .ForMember(d => d.TechnicianId, opt => opt.MapFrom(s => s.Wallet != null ? s.Wallet.TechnicianId : 0))
            .ForMember(d => d.TechnicianName, opt => opt.MapFrom(s => s.Wallet != null && s.Wallet.Technician != null ? s.Wallet.Technician.FullName : string.Empty))
            .ForMember(d => d.TechnicianPhone, opt => opt.MapFrom(s => s.Wallet != null && s.Wallet.Technician != null ? s.Wallet.Technician.PhoneNumber : string.Empty))
            .ForMember(d => d.CurrentWalletBalance, opt => opt.MapFrom(s => s.Wallet != null ? s.Wallet.Balance : 0m));

        // =========================================================================
        // 4. User Mappings
        // =========================================================================
        CreateMap<User, AdminUserItemViewModel>()
            .ForMember(d => d.Role, opt => opt.MapFrom(s => s is Admin ? "Admin" : (s is Technician ? "Technician" : "Customer")))
            .ForMember(d => d.ViolationsCount, opt => opt.MapFrom(s => s is Technician ? ((Technician)s).Violations.Count : 0))
            .ForMember(d => d.BookingsCount, opt => opt.MapFrom(s => s is Customer ? ((Customer)s).Bookings.Count : (s is Technician ? ((Technician)s).Bookings.Count : 0)));

        // =========================================================================
        // 5. Service & Settings Mappings
        // =========================================================================
        CreateMap<Service, AdminServiceItemViewModel>()
            .ForMember(d => d.TechniciansCount, opt => opt.MapFrom(s => s.Technicians.Count));
    }
}

