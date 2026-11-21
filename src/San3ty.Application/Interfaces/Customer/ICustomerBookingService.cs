using San3ty.Application.ViewModels.Customer;
using San3ty.Domain.Enums;

namespace San3ty.Application.Interfaces.Customer;

public interface ICustomerBookingService
{
    Task<CreateBookingViewModel?> GetBookingFormAsync(int technicianId, int customerId);
    Task<int> CreateBookingRequestAsync(CreateBookingViewModel input, int customerId);
    Task<BookingCheckoutViewModel?> GetCheckoutDetailsAsync(int bookingId, int customerId);
    Task<bool> ConfirmBookingDepositPaymentAsync(int bookingId, string paymentMethod, int customerId);
    Task<BookingTrackingViewModel?> GetBookingTrackingDetailsAsync(int bookingId, int customerId);
    Task<CustomerBookingsListViewModel> GetCustomerBookingsArchiveAsync(int customerId, BookingStatus? status = null, string? filterGroup = null, string? searchQuery = null);
    Task<bool> CancelBookingAsync(int bookingId, string reason, int customerId);
}
