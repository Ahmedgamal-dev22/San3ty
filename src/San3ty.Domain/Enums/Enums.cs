namespace San3ty.Domain.Enums;

// حالة نشاط الحساب (نشط ومسموح له بالعمل أو مجمد وموقوف بقرار إداري)
public enum AccountStatus 
{ 
    Active,     // نشط
    Suspended   // مجمّد وموقوف
}

// حالة فحص وتوثيق أوراق الفني من قِبل إدارة المنصة
public enum VerificationStatus 
{ 
    Pending,    // قيد المراجعة والفحص
    Verified,   // معتمد وموثق رسمياً
    Rejected    // مرفوض لعدم استيفاء الشروط
}

// أنواع المستندات الثبوتية المطلوبة للفني
public enum DocumentType 
{ 
    PersonalPhoto,  // الصورة الشخصية الرسمية
    NationalId,     // بطاقة الرقم القومي (وجه وظهر)
    CriminalRecord  // صحيفة الحالة الجنائية (الفيش الجنائي)
}

// حالة مراجعة المستند المرفوع
public enum DocReviewStatus 
{ 
    Pending,        // قيد الفحص
    Accepted,       // مقبول ومطابق
    NeedsReupload   // يحتاج إعادة رفع لصورة أوضح
}

// الغرض من إرسال رمز التحقق OTP
public enum OtpPurpose 
{ 
    Registration,   // تأكيد الحساب عند التسجيل لأول مرة
    PasswordReset   // إعادة تعيين واسترجاع كلمة المرور
}

// حالة خانة الوقت في جدول المواعيد
public enum SlotType 
{ 
    Available,  // متاح للحجز
    Blocked     // محجوز أو مجدول كإجازة شخصية
}

// فترات الزيارة المتاحة خلال اليوم
public enum TimeSlot 
{ 
    Morning,    // صباحاً (9 ص - 1 م)
    Afternoon,  // ظهراً (1 م - 5 م)
    Evening     // مساءً (5 م - 9 م)
}

// دورة حياة وتدرج مراحل طلب الحجز والصيانة خطوة بخطوة
public enum BookingStatus 
{ 
    Pending,        // 1. طلب جديد بانتظار رد الفني
    Accepted,       // 2. الفني وافق ومستعد للميعاد
    Rejected,       // تم الرفض من الفني لعدم التفرغ
    Rescheduled,    // الفني اقترح ميعاد بديل بانتظار رد العميل
    Confirmed,      // 3. تم اعتماد الميعاد وسداد العربون
    InProgress,     // 4. الفني وصل وجاري تنفيذ الفحص والصيانة الميدانية
    Completed,      // 5. تم إنهاء الشغل وإصدار الفاتورة وتفعيل الضمان
    Cancelled       // ملغي مع تطبيق سياسة الإلغاء واسترداد الرسوم
}

// الطرف المسؤول عن إلغاء الحجز
public enum CancelledBy 
{ 
    Customer,   // الإلغاء تم من جهة العميل
    Technician, // الإلغاء تم من جهة الفني
    Admin       // الإلغاء تم بقرار إداري من المنصة
}

// نوع الملفات المرفوعة لوصف العطل (صور وفيديوهات)
public enum MediaType 
{ 
    Image,  // صورة فوتوغرافية
    Video   // مقطع فيديو
}

// حالة طلب التكلفة الإضافية لقطع الغيار
public enum ExtraCostStatus 
{ 
    Pending,    // الفني طلب مبلغا إضافيا وينتظر موافقة العميل
    Approved,   // العميل وافق على التكلفة
    Paid,       // تم السداد إلكترونياً
    Rejected    // العميل رفض التكلفة الإضافية
}

// تصنيف بنود الفاتورة الرقمية النهائية
public enum ItemType 
{ 
    InspectionFee,  // رسوم الكشف والمعاينة الموحدة
    Repair,         // مصنعية الإصلاح واليد العاملة
    SparePart,      // قطع غيار ومستلزمات صيانة
    ExtraCost,      // مصاريف وتكاليف إضافية معتمدة
    Other           // بنود أخرى متنوعة
}

// حالة سداد الفاتورة النهائية
public enum InvoicePaymentStatus 
{ 
    Unpaid, // الفاتورة صادرة وبانتظار سداد المتبقي بعد خصم العربون
    Paid    // مسددة بالكامل وفترة الضمان مفعلة
}

// نوع المعاملة المالية في المنظومة
public enum PaymentType 
{ 
    Deposit,    // عربون جدية الحجز (150 ج.م ثابتة)
    ExtraCost,  // قيمة قطع الغيار الإضافية
    Balance     // متبقي الفاتورة بعد إنهاء العمل
}

// حالة حركة الدفع الإلكتروني
public enum PaymentStatus 
{ 
    Pending,            // قيد التنفيذ بالبوابة
    Succeeded,          // تم الخصم بنجاح
    Failed,             // فشلت العملية
    Refunded,           // تم استرداد المبلغ بالكامل
    PartiallyRefunded   // تم استرداد جزء من المبلغ
}

// سبب استرداد المبالغ المالية لحساب العميل
public enum RefundReason 
{ 
    CustomerCancelEarly,    // إلغاء مبكر من العميل (استرداد كامل العربون)
    CustomerCancelLate,     // إلغاء متأخر (استرداد 50% وتوزيع الباقي)
    TechnicianCancel,       // إلغاء من الفني (استرداد فوري للعميل مع تعويض)
    ComplaintResolution     // استرداد ناتج عن قرار إداري لفض نزاع
}

// حالة تنفيذ عملية الاسترداد
public enum RefundStatus 
{ 
    Pending,    // قيد المراجعة والتحويل
    Completed,  // تم التحويل بنجاح للمحفظة
    Failed      // تعذر التحويل
}

// حركات وسجل المحفظة المالية للفني والمنصة
public enum TransactionType 
{ 
    DepositPayment,         // دفع عربون من العميل
    ExtraCostPayment,       // سداد تكلفة إضافية
    BalancePayment,         // سداد متبقي الفاتورة
    Refund,                 // استرداد أموال للعميل
    PlatformCommission,     // استقطاع عمولة المنصة (15%)
    TechnicianEarning,      // إضافة صافي ربح الفني في المحفظة
    CancellationFeeShare,   // حصة تعويض الإلغاء المتأخر
    Withdrawal              // طلب سحب أرباح الفني كاش
}

// حالة طلب سحب الأرباح من المحفظة (انستاباي / فودافون كاش)
public enum WithdrawalStatus 
{ 
    Pending = 0,    // قيد المراجعة الإدارية
    Approved = 1,   // تمت الموافقة وجاري التجهيز للصرف
    Rejected = 2,   // مرفوض من الإدارة مع ذكر السبب
    Processing = 3, // جاري تنفيذ التحويل اليدوي الفعلي
    Paid = 4,       // تم التحويل الفعلي وتأكيد الصرف
    Cancelled = 5   // تم الإلغاء بواسطة الفني قبل المراجعة
}

// حالة مطالبة صيانة الضمان المجانية
public enum WarrantyStatus 
{ 
    Pending,    // العميل قدم مطالبة ضمان خلال الـ 7 أيام
    Approved,   // تم قبول المطالبة وتوجيه الفني للمعاينة
    Rejected,   // مرفوضة لخروج العطل عن نطاق الشغل المنفذ
    Completed   // تم تنفيذ الصيانة المجانية وإغلاق الطلب
}

// نوع القرار الإداري لحل نزاعات وشكاوى العملاء
public enum ResolutionType 
{ 
    FreeReplacementVisit,   // زيارة فحص ومعاينة مجانية مع فني بديل
    Refund,                 // استرداد المبلغ المسدد للعميل
    SupervisorInspection    // نزول مشرف هندسي من المنصة للفحص الميداني
}

// درجة خطورة وأولوية الشكوى
public enum Severity 
{ 
    Normal, // شكوى عادية
    Severe  // شكوى عاجلة وشديدة الخطورة
}

// حالة الشكوى والنزاع في لوحة الإدارة
public enum ComplaintStatus 
{ 
    Open,           // شكوى مفتوحة جديدة
    UnderReview,    // قيد الدراسة وسماع أقوال الطرفين
    Resolved,       // تم حل النزاع وصدور القرار الإداري
    Rejected        // شكوى كيدية أو مرفوضة
}

// أنواع المخالفات الإدارية المسجلة على الفنيين
public enum ViolationType 
{ 
    LateCancellation    // إلغاء الحجز في وقت متأخر قبل الميعاد
}
