using San3ty.Application.ViewModels.Technician;

namespace San3ty.Application.Interfaces.Technicians;

// واجهة خدمات تكاليف الحجز، طلبات قطع الغيار الإضافية، وإصدار الفواتير الرقمية للفني
public interface IBookingCostService
{
    // جلب نموذج طلب تكلفة إضافية لقطع الغيار
    Task<RequestExtraCostViewModel?> GetExtraCostRequestFormAsync(int bookingId, int technicianId);
    
    // إرسال طلب التكلفة الإضافية للعميل للموافقة عليها
    Task<bool> RequestExtraCostAsync(RequestExtraCostViewModel model, int technicianId);

    // جلب نموذج إعداد وإصدار الفاتورة الرقمية النهائية
    Task<IssueInvoiceViewModel?> GetIssueInvoiceFormAsync(int bookingId, int technicianId);
    
    // اعتماد وإصدار الفاتورة الرقمية واحتساب عمولة المنصة 15%
    Task<bool> IssueInvoiceAsync(IssueInvoiceViewModel model, int technicianId);

    // جلب نموذج اعتذار وإلغاء الحجز من قِبل الفني
    Task<CancelBookingViewModel?> GetCancelBookingFormAsync(int bookingId, int technicianId);
    
    // تنفيذ إلغاء الحجز وتطبيق شروط وسياسة الإلغاء
    Task<bool> CancelBookingAsync(CancelBookingViewModel model, int technicianId);
}

