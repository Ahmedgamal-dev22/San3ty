using San3ty.Application.Common;
using San3ty.Application.ViewModels.Customer;
using San3ty.Domain.Enums;

namespace San3ty.Application.Interfaces.Customer;

// واجهة خدمات حجز الفنيين، دفع العربون، والتتبع المباشر للعميل
public interface ICustomerBookingService
{
    // جلب نموذج إنشاء طلب حجز جديد وتحديد الميعاد
    Task<CreateBookingViewModel?> GetBookingFormAsync(int technicianId, int customerId);
    
    // حفظ طلب الحجز وحجز الفترة الزمنية مؤقتاً
    Task<int> CreateBookingRequestAsync(CreateBookingViewModel input, int customerId);
    
    // شاشة الدفع لتأكيد سداد عربون الكشف (150 ج.م)
    Task<BookingCheckoutViewModel?> GetCheckoutDetailsAsync(int bookingId, int customerId);
    
    // تأكيد سداد العربون إلكترونياً والتحقق الجغرافي وتغيير حالة الحجز لمؤكد
    Task<(bool Success, string? ErrorMessage)> ConfirmBookingDepositPaymentAsync(int bookingId, string paymentMethod, int customerId, PaymentLocationDto? location = null);
    
    // إنشاء جلسة دفع رسمية وآمنة عبر Stripe Checkout Sessions بعد التحقق الصارم في الباك إند
    Task<(bool Success, string? ErrorMessage, string? CheckoutUrl, string? SessionId)> CreateDepositCheckoutSessionAsync(
        int bookingId, 
        int customerId, 
        PaymentLocationDto? location, 
        string successUrl, 
        string cancelUrl);

    // معالجة تأكيد السداد الرسمي من Stripe (عبر Webhook أو استرجاع الجلسة المؤكدة)
    Task<(bool Success, string? ErrorMessage)> ProcessStripeCheckoutCompletedAsync(string sessionId);
    
    // استعراض تفاصيل وتتبع مراحل الزيارة خطوة بخطوة بالـ Stepper
    Task<BookingTrackingViewModel?> GetBookingTrackingDetailsAsync(int bookingId, int customerId);
    
    // أرشيف وسجل طلبات الحجز السابقة والحالية للعميل مع الفلترة
    Task<CustomerBookingsListViewModel> GetCustomerBookingsArchiveAsync(int customerId, BookingStatus? status = null, string? filterGroup = null, string? searchQuery = null);
    
    // إلغاء الحجز وتطبيق سياسة استرداد العربون
    Task<bool> CancelBookingAsync(int bookingId, string reason, int customerId);

    // موافقة العميل على الموعد البديل المقترح من الفني
    Task<bool> AcceptRescheduleAsync(int bookingId, int customerId);
}
