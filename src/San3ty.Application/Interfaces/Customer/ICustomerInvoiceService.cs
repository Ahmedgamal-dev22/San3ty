using San3ty.Application.Common;
using San3ty.Application.ViewModels.Customer;

namespace San3ty.Application.Interfaces.Customer;

// واجهة استعراض وسداد الفواتير الرقمية وتأكيد التكاليف الإضافية للعميل
public interface ICustomerInvoiceService
{
    // تفاصيل الفاتورة الرسمية وبنود الكشف والمصنعية وقطع الغيار
    Task<CustomerInvoiceViewModel?> GetInvoiceDetailsAsync(int bookingId, int customerId);
    
    // سداد متبقي الفاتورة بالتحقق الجغرافي وبدء تفعيل فترة الضمان المجاني (7 أيام)
    Task<(bool Success, string? ErrorMessage)> PayInvoiceRemainingBalanceAsync(int bookingId, string paymentMethod, int customerId, PaymentLocationDto? location = null);
    
    // تفاصيل طلب التكلفة الإضافية لقطع الغيار المعلقة
    Task<ReviewExtraCostViewModel?> GetExtraCostDetailsAsync(int bookingId, int customerId);
    
    // إرسال رد العميل على التكلفة الإضافية (الموافقة أو الرفض)
    Task<bool> RespondToExtraCostAsync(int bookingId, bool approve, int customerId);
}
