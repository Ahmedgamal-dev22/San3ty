using San3ty.Domain.Enums;

namespace San3ty.Domain.Services;

// نتيجة عملية احتساب مبالغ الإلغاء والاسترداد والتعويضات
public record CancellationCalculation(
    decimal RefundAmount,           // المبلغ المسترد لمحفظة العميل
    decimal PenaltyAmount,          // قيمة غرامة الإلغاء المستقطعة
    decimal TechnicianShare,        // حصة الفني كتعويض عن حجز وقته
    decimal PlatformShare,          // حصة المنصة الإدارية
    bool IsLateCancellation);       // هل الإلغاء تم في وقت متأخر (أقل من 24 ساعة)

// سياسة الإلغاء الرسمية للمنصة وفق متطلبات (REQ-4.1)
public static class CancellationPolicy
{
    // احتساب نسب الاسترداد والتعويضات عند إلغاء الحجز
    public static CancellationCalculation Calculate(
        CancelledBy cancelledBy,
        decimal depositAmount,
        DateTime appointmentTime,
        DateTime cancellationTime)
    {
        var hoursRemaining = (appointmentTime - cancellationTime).TotalHours;
        var isLate = hoursRemaining < 24; // الإلغاء يعتبر متأخراً إذا كان المتبقي أقل من 24 ساعة

        // 1. حالة الإلغاء من قِبل العميل
        if (cancelledBy == CancelledBy.Customer)
        {
            // إلغاء مبكر (قبل الميعاد بأكثر من 24 ساعة): استرداد العربون بالكامل 100%
            if (!isLate)
            {
                return new CancellationCalculation(
                    RefundAmount: depositAmount,
                    PenaltyAmount: 0m,
                    TechnicianShare: 0m,
                    PlatformShare: 0m,
                    IsLateCancellation: false);
            }

            // إلغاء متأخر (أقل من 24 ساعة): خصم غرامة 50% وتوزيعها مناصفة بين الفني والمنصة
            var penalty = Math.Round(depositAmount * 0.50m, 2);
            var refund = depositAmount - penalty;
            var techShare = Math.Round(penalty * 0.50m, 2);  // تعويض الفني عن ضياع الميعاد
            var platformShare = penalty - techShare;         // رسوم تشغيل المنصة

            return new CancellationCalculation(
                RefundAmount: refund,
                PenaltyAmount: penalty,
                TechnicianShare: techShare,
                PlatformShare: platformShare,
                IsLateCancellation: true);
        }
        // 2. حالة الإلغاء من قِبل الفني: العميل يسترد العربون بالكامل 100% وتُسجل مخالفة على الفني
        else
        {
            return new CancellationCalculation(
                RefundAmount: depositAmount,
                PenaltyAmount: 0m,
                TechnicianShare: 0m,
                PlatformShare: 0m,
                IsLateCancellation: isLate);
        }
    }
}
