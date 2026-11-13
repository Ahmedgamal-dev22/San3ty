using San3ty.Application.ViewModels.Customer;

namespace San3ty.Application.Interfaces.Customer;

public interface ICustomerInvoiceService
{
    Task<CustomerInvoiceViewModel?> GetInvoiceDetailsAsync(int bookingId, int customerId);
    Task<bool> PayInvoiceRemainingBalanceAsync(int bookingId, string paymentMethod, int customerId);
    Task<ReviewExtraCostViewModel?> GetExtraCostDetailsAsync(int bookingId, int customerId);
    Task<bool> RespondToExtraCostAsync(int bookingId, bool approve, int customerId);
}
