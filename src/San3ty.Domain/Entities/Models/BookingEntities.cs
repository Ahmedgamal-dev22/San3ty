using San3ty.Domain.Enums;

namespace San3ty.Domain.Entities.Models;

// كيان طلب الحجز والصيانة الرئيسي (يمثل دورة العمل كاملة بين العميل والفني)
public class Booking
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty; // رقم الطلب المرجعي مثل ORD-8842
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public int TechnicianId { get; set; }
    public Technician? Technician { get; set; }
    public int ServiceId { get; set; }
    public Service? Service { get; set; }

    public string ProblemDescription { get; set; } = string.Empty;  // شرح وتفاصيل العطل
    public string Governorate { get; set; } = string.Empty;         // المحافظة
    public string District { get; set; } = string.Empty;            // المنطقة أو الحي
    public string AddressDetails { get; set; } = string.Empty;      // تفاصيل العنوان والعمارة
    public double? Latitude { get; set; }                           // إحداثيات خط العرض للمعاينة
    public double? Longitude { get; set; }                          // إحداثيات خط الطول للمعاينة

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? PreferredDate { get; set; }                    // التاريخ المقترح من العميل
    public TimeSlot PreferredTimeSlot { get; set; } = TimeSlot.Morning;
    public DateTime? ConfirmedDateTime { get; set; }                // الموعد المؤكد النهائي بعد قبول الفني
    public BookingStatus Status { get; set; } = BookingStatus.Pending;

    public decimal DepositAmount { get; set; }                      // عربون الكشف الموحد (150 ج.م)
    public CancelledBy? CancelledBy { get; set; }
    public string? CancellationReason { get; set; }
    public DateTime? CompletedAt { get; set; }                      // وقت إنهاء الصيانة وإصدار الفاتورة

    public Invoice? Invoice { get; set; }
    public Review? Review { get; set; }
    public ICollection<BookingMedia> Media { get; set; } = new List<BookingMedia>();
    public ICollection<ExtraCostRequest> ExtraCostRequests { get; set; } = new List<ExtraCostRequest>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    public ICollection<WarrantyRequest> WarrantyRequests { get; set; } = new List<WarrantyRequest>();
    public ICollection<Complaint> Complaints { get; set; } = new List<Complaint>();

    // قواعد منطق العمل للانتقال السليم بين حالات الحجز (State Machine)
    public bool CanTransitionTo(BookingStatus next) => (Status, next) switch
    {
        (BookingStatus.Pending, BookingStatus.Accepted) => true,
        (BookingStatus.Pending, BookingStatus.Rejected) => true,
        (BookingStatus.Pending, BookingStatus.Rescheduled) => true,
        (BookingStatus.Accepted, BookingStatus.Confirmed) => true,
        (BookingStatus.Accepted, BookingStatus.Rescheduled) => true,
        (BookingStatus.Rescheduled, BookingStatus.Accepted) => true,
        (BookingStatus.Rescheduled, BookingStatus.Confirmed) => true,
        (BookingStatus.Confirmed, BookingStatus.InProgress) => true,
        (BookingStatus.InProgress, BookingStatus.Completed) => true,
        (_, BookingStatus.Cancelled) => Status != BookingStatus.Completed && Status != BookingStatus.Cancelled && Status != BookingStatus.InProgress && Status != BookingStatus.Rejected,
        _ => false
    };

    // التحقق من سريان فترة الضمان (صالح لمدة 7 أيام بدءاً من تاريخ إتمام الصيانة)
    public bool IsWarrantyActive(DateTime now) =>
        Status == BookingStatus.Completed &&
        CompletedAt.HasValue &&
        now <= CompletedAt.Value.AddDays(7);
}

// ملفات الصور والفيديو المرفقة لوصف العطل
public class BookingMedia
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public Booking? Booking { get; set; }
    public string FileUrl { get; set; } = string.Empty;
    public MediaType MediaType { get; set; } = MediaType.Image;
    public int? AiSuggestedServiceId { get; set; } // التخصص المقترح بواسطة الذكاء الاصطناعي
}

// طلب تكلفة إضافية لقطع الغيار والمستلزمات الطارئة أثناء المعاينة
public class ExtraCostRequest
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public Booking? Booking { get; set; }
    public string Description { get; set; } = string.Empty; // وصف قطع الغيار المطلوبة
    public decimal Amount { get; set; }                     // التكلفة الإضافية المطلوبة
    public string? ImageUrl { get; set; }                   // صورة قطعة الغيار القديمة أو الفاتورة
    public ExtraCostStatus Status { get; set; } = ExtraCostStatus.Pending;
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public DateTime? RespondedAt { get; set; }
    public DateTime? PaidAt { get; set; }
}

// الفاتورة الرقمية الرسمية وحساب العمولات وصافي مستحقات الفني
public class Invoice
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public Booking? Booking { get; set; }
    public decimal InspectionFee { get; set; }          // رسوم الكشف الموحدة
    public decimal RepairCost { get; set; }             // تكلفة الإصلاح والمصنعية
    public decimal TotalAmount { get; set; }            // إجمالي قيمة الفاتورة
    public decimal DepositPaid { get; set; }            // العربون المسدد مسبقاً
    public decimal ExtraCostPaid { get; set; }          // التكاليف الإضافية المسددة مسبقاً
    public decimal RemainingAmount { get; set; }        // المبلغ المتبقي تحصيله نقداً أو إلكترونياً
    public decimal CommissionRate { get; set; } = 0.15m;// نسبة عمولة المنصة (15%)
    public decimal CommissionAmount { get; set; }       // قيمة عمولة المنصة
    public decimal NetToTechnician { get; set; }        // صافي ربح الفني من الطلب
    public string? TechnicalNotes { get; set; }         // تقرير الفني والملاحظات الهندسية
    public InvoicePaymentStatus PaymentStatus { get; set; } = InvoicePaymentStatus.Unpaid;
    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;

    public ICollection<InvoiceItem> Items { get; set; } = new List<InvoiceItem>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();

    // إعادة احتساب الفاتورة وعمولة المنصة 15% وصافي الأرباح آلياً
    public void Recalculate()
    {
        TotalAmount = Items.Sum(i => i.Amount);
        CommissionAmount = Math.Round(TotalAmount * CommissionRate, 2);
        NetToTechnician = TotalAmount - CommissionAmount;
        RemainingAmount = Math.Max(0, TotalAmount - DepositPaid - ExtraCostPaid);
    }
}

// بنود الفاتورة التفصيلية (كشف، مصنعية، قطع غيار) التي ينطبق عليها الضمان
public class InvoiceItem
{
    public int Id { get; set; }
    public int InvoiceId { get; set; }
    public Invoice? Invoice { get; set; }
    public ItemType ItemType { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }

    public ICollection<WarrantyRequest> WarrantyRequests { get; set; } = new List<WarrantyRequest>();
}
