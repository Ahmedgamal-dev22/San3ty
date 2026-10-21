using San3ty.Application.ViewModels.Technician;
using San3ty.Domain.Entities;
using San3ty.Domain.Enums;

namespace San3ty.Application.Interfaces;

public interface ITechnicianService
{
    Task<TechnicianDashboardVm> GetDashboardAsync(int technicianId);
    Task<List<BookingItemVm>> GetIncomingBookingsAsync(int technicianId);
    Task<List<BookingItemVm>> GetActiveBookingsAsync(int technicianId);
    Task<List<BookingItemVm>> GetBookingHistoryAsync(int technicianId, BookingStatus? status = null);
    Task<BookingDetailsVm?> GetBookingDetailsAsync(int bookingId, int technicianId);

    Task<bool> AcceptBookingAsync(int bookingId, int technicianId);
    Task<bool> RejectBookingAsync(int bookingId, int technicianId, string reason);
    Task<bool> ProposeRescheduleAsync(int bookingId, int technicianId, DateTime newDate, TimeSlot newSlot);
    Task<bool> StartServiceAsync(int bookingId, int technicianId);

    Task<RequestExtraCostVm?> GetExtraCostRequestFormAsync(int bookingId, int technicianId);
    Task<bool> RequestExtraCostAsync(RequestExtraCostVm model, int technicianId);

    Task<IssueInvoiceVm?> GetIssueInvoiceFormAsync(int bookingId, int technicianId);
    Task<bool> IssueInvoiceAsync(IssueInvoiceVm model, int technicianId);

    Task<CancelBookingVm?> GetCancelBookingFormAsync(int bookingId, int technicianId);
    Task<bool> CancelBookingAsync(CancelBookingVm model, int technicianId);

    Task<TechnicianCalendarVm> GetCalendarAsync(int technicianId);
    Task<bool> AddSlotAsync(int technicianId, AddSlotInputVm model);
    Task<bool> DeleteSlotAsync(int slotId, int technicianId);

    Task<TechnicianWalletVm> GetWalletAsync(int technicianId);
    Task<bool> RequestWithdrawalAsync(int technicianId, decimal amount);

    Task<TechnicianReviewsVm> GetReviewsAsync(int technicianId);

    Task<TechnicianProfileVm> GetProfileAsync(int technicianId);
    Task<bool> UpdateProfileAsync(TechnicianProfileVm model, int technicianId);
    Task<bool> AddServiceAreaAsync(int technicianId, string governorate, string district);
    Task<bool> DeleteServiceAreaAsync(int areaId, int technicianId);

    Task<TechnicianAccountStatusVm> GetAccountStatusAsync(int technicianId);
    Task<List<Technician>> GetAllMockTechniciansAsync();

    // Technician Registration via POST
    Task<int> CreateTechnicianAsync(CreateTechnicianVm model);
    Task<List<Service>> GetAllServicesAsync();
}
