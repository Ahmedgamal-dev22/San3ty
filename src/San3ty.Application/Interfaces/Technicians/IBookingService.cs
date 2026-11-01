using San3ty.Application.ViewModels.Technician;
using San3ty.Domain.Enums;

namespace San3ty.Application.Interfaces.Technicians;

public interface IBookingService
{
    Task<List<BookingItemVm>> GetIncomingBookingsAsync(int technicianId);
    Task<List<BookingItemVm>> GetActiveBookingsAsync(int technicianId);
    Task<List<BookingItemVm>> GetBookingHistoryAsync(int technicianId, BookingStatus? status = null);
    Task<BookingDetailsVm?> GetBookingDetailsAsync(int bookingId, int technicianId);

    Task<bool> AcceptBookingAsync(int bookingId, int technicianId);
    Task<bool> RejectBookingAsync(int bookingId, int technicianId, string reason);
    Task<bool> ProposeRescheduleAsync(int bookingId, int technicianId, DateTime newDate, TimeSlot newSlot);
    Task<bool> StartServiceAsync(int bookingId, int technicianId);
}

