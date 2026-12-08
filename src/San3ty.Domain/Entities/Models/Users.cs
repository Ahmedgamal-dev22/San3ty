using San3ty.Domain.Enums;

namespace San3ty.Domain.Entities.Models;

// الكيان الأساسي المجرد لكافة مستخدمي المنظومة (Table-Per-Hierarchy Inheritance)
public abstract class User
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;        // الاسم الكامل
    public string PhoneNumber { get; set; } = string.Empty;     // رقم الهاتف (فريد ومميز في قاعدة البيانات)
    public string Email { get; set; } = string.Empty;           // البريد الإلكتروني
    public string PasswordHash { get; set; } = string.Empty;    // كلمة المرور المشفرة
    public AccountStatus AccountStatus { get; set; } = AccountStatus.Active;
    public bool IsEmailVerified { get; set; }                   // هل البريد الإلكتروني مؤكد
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? EmailVerifiedAt { get; set; }
    public string PreferredLanguage { get; set; } = "ar";       // اللغة المفضلة (ar / en)

    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    public ICollection<OtpVerification> OtpVerifications { get; set; } = new List<OtpVerification>();

    public bool IsActive() => AccountStatus == AccountStatus.Active;
}

// حساب العميل (طالب خدمات الصيانة المنزلية)
public class Customer : User
{
    public string Governorate { get; set; } = string.Empty;     // المحافظة
    public string District { get; set; } = string.Empty;        // الحي / المدينة
    public string AddressDetails { get; set; } = string.Empty;  // تفاصيل الشارع والعمارة
    public DateTime? TermsAcceptedAt { get; set; }

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
    public ICollection<Complaint> Complaints { get; set; } = new List<Complaint>();
    public ICollection<WarrantyRequest> WarrantyRequests { get; set; } = new List<WarrantyRequest>();
}

// حساب الفني الحرفي المعتمد (مقدم خدمة الصيانة)
public class Technician : User
{
    public int ServiceId { get; set; }                          // التخصص الرئيسي (سباكة، كهرباء، تكييف، ...)
    public Service? Service { get; set; }
    public int YearsOfExperience { get; set; }                  // سنوات الخبرة الميدانية
    public string Bio { get; set; } = string.Empty;             // نبذة عن المهارات والأعمال
    public string ProfilePhotoUrl { get; set; } = string.Empty; // صورة الملف الشخصي
    public VerificationStatus VerificationStatus { get; set; } = VerificationStatus.Pending;
    public decimal AverageRating { get; set; }                  // متوسط تقييم العملاء (من 5 نجوم)

    public Wallet? Wallet { get; set; }                         // المحفظة المالية لإيداع الأرباح وسحبها
    public ICollection<TechnicianDocument> Documents { get; set; } = new List<TechnicianDocument>();
    public ICollection<ServiceArea> ServiceAreas { get; set; } = new List<ServiceArea>();
    public ICollection<AvailabilitySlot> AvailabilitySlots { get; set; } = new List<AvailabilitySlot>();
    public ICollection<Violation> Violations { get; set; } = new List<Violation>();
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();

    // شرط أهلية استقبال الحجوزات: الحساب نشط + الأوراق معتمدة وموثقة من الإدارة
    public bool IsEligibleForBooking() =>
        AccountStatus == AccountStatus.Active &&
        VerificationStatus == VerificationStatus.Verified;
}

// حساب مدير ومسؤول المنصة (Admin)
public class Admin : User
{
    public DateTime? LastLoginAt { get; set; }
}
