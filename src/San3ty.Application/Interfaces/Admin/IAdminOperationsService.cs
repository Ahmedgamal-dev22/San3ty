using San3ty.Application.ViewModels.Admin;
using San3ty.Domain.Enums;

namespace San3ty.Application.Interfaces.Admin;

public interface IAdminOperationsService
{
    Task<AdminBookingListViewModel> GetBookingsListAsync(BookingStatus? status, string? search, int pageNumber = 1, int pageSize = 15);
    Task<AdminBookingDetailsViewModel?> GetBookingDetailsAsync(int bookingId);
    Task<bool> AdminCancelBookingAsync(AdminCancelBookingInputViewModel input, int adminId);

    Task<AdminReviewListViewModel> GetReviewsListAsync(bool? isHidden, string? search);
    Task<bool> ToggleReviewVisibilityAsync(int reviewId, int adminId);

    Task<AdminWarrantyListViewModel> GetWarrantyClaimsListAsync(WarrantyStatus? status);
    Task<bool> UpdateWarrantyStatusAsync(UpdateWarrantyStatusInputViewModel input, int adminId);

    Task<AdminTransactionListViewModel> GetTransactionsListAsync(TransactionType? type, string? search);
}
