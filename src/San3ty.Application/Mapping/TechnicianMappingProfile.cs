using AutoMapper;
using San3ty.Application.ViewModels.Technician;
using San3ty.Domain.Entities;
using San3ty.Domain.Enums;

namespace San3ty.Application.Mapping;

public class TechnicianMappingProfile : Profile
{
    public TechnicianMappingProfile()
    {
        CreateMap<Technician, TechnicianDashboardVm>()
            .ForMember(d => d.TechnicianId, opt => opt.MapFrom(s => s.Id))
            .ForMember(d => d.ServiceName, opt => opt.MapFrom(s => s.Service != null ? s.Service.NameAr : string.Empty))
            .ForMember(d => d.InspectionFee, opt => opt.MapFrom(s => s.Service != null ? s.Service.InspectionFee : 0m))
            .ForMember(d => d.WalletBalance, opt => opt.MapFrom(s => s.Wallet != null ? s.Wallet.Balance : 0m))
            .ForMember(d => d.ActiveViolationsCount, opt => opt.MapFrom(s => s.Violations.Count));

        CreateMap<Technician, TechnicianProfileVm>()
            .ForMember(d => d.ServiceName, opt => opt.MapFrom(s => s.Service != null ? s.Service.NameAr : string.Empty))
            .ForMember(d => d.InspectionFee, opt => opt.MapFrom(s => s.Service != null ? s.Service.InspectionFee : 0m));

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

        CreateMap<ExtraCostRequest, ExtraCostItemVm>();
        CreateMap<Invoice, InvoiceSummaryVm>();
        CreateMap<InvoiceItem, InvoiceItemDetailVm>();

        CreateMap<Review, ReviewItemVm>()
            .ForMember(d => d.CustomerName, opt => opt.MapFrom(s => s.Customer != null ? s.Customer.FullName : "عميل منصة"));

        CreateMap<FinancialTransaction, TransactionVm>();
        CreateMap<WithdrawalRequest, WithdrawalRequestVm>();

        CreateMap<Violation, ViolationVm>()
            .ForMember(d => d.OrderNumber, opt => opt.MapFrom(s => s.Booking != null ? s.Booking.OrderNumber : "-"));
    }
}
