using San3ty.Application.ViewModels.Technician;

namespace San3ty.Application.Interfaces.Technicians;

public interface IBookingCostService
{
    Task<RequestExtraCostViewModel?> GetExtraCostRequestFormAsync(int bookingId, int technicianId);
    Task<bool> RequestExtraCostAsync(RequestExtraCostViewModel model, int technicianId);

    Task<IssueInvoiceViewModel?> GetIssueInvoiceFormAsync(int bookingId, int technicianId);
    Task<bool> IssueInvoiceAsync(IssueInvoiceViewModel model, int technicianId);

    Task<CancelBookingViewModel?> GetCancelBookingFormAsync(int bookingId, int technicianId);
    Task<bool> CancelBookingAsync(CancelBookingViewModel model, int technicianId);
}

