using San3ty.Application.ViewModels.Customer;

namespace San3ty.Application.Interfaces.Customer;

public interface ICustomerSupportService
{
    Task<SubmitReviewViewModel?> GetReviewFormAsync(int bookingId, int customerId);
    Task<bool> SubmitReviewAsync(SubmitReviewViewModel input, int customerId);
    Task<SubmitWarrantyClaimViewModel?> GetWarrantyClaimFormAsync(int invoiceItemId, int customerId);
    Task<bool> SubmitWarrantyClaimAsync(SubmitWarrantyClaimViewModel input, int customerId);
    Task<SubmitComplaintViewModel?> GetComplaintFormAsync(int bookingId, int customerId);
    Task<bool> SubmitComplaintAsync(SubmitComplaintViewModel input, int customerId);
}
