using San3ty.Application.ViewModels.Technician;

namespace San3ty.Application.Interfaces.Technicians;

public interface IBookingCostService
{
    Task<RequestExtraCostVm?> GetExtraCostRequestFormAsync(int bookingId, int technicianId);
    Task<bool> RequestExtraCostAsync(RequestExtraCostVm model, int technicianId);

    Task<IssueInvoiceVm?> GetIssueInvoiceFormAsync(int bookingId, int technicianId);
    Task<bool> IssueInvoiceAsync(IssueInvoiceVm model, int technicianId);

    Task<CancelBookingVm?> GetCancelBookingFormAsync(int bookingId, int technicianId);
    Task<bool> CancelBookingAsync(CancelBookingVm model, int technicianId);
}

