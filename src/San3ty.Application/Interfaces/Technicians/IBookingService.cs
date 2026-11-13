using San3ty.Application.ViewModels.Technician;
using San3ty.Domain.Enums;

namespace San3ty.Application.Interfaces.Technicians;

public interface IBookingService
{
    Task<List<BookingItemViewModel>> GetIncomingBookingsAsync(int technicianId);
    Task<List<BookingItemViewModel>> GetActiveBookingsAsync(int technicianId);
    Task<List<BookingItemViewModel>> GetBookingHistoryAsync(int technicianId, BookingStatus? status = null);
    Task<BookingDetailsViewModel?> GetBookingDetailsAsync(int bookingId, int technicianId);

    Task<bool> AcceptBookingAsync(int bookingId, int technicianId);
    Task<bool> RejectBookingAsync(int bookingId, int technicianId, string reason);
    Task<bool> ProposeRescheduleAsync(int bookingId, int technicianId, DateTime newDate, TimeSlot newSlot);
    Task<bool> StartServiceAsync(int bookingId, int technicianId);
}

