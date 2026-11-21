using System.ComponentModel.DataAnnotations;

namespace San3ty.Application.ViewModels.Account;

public class RegisterViewModel
{
    [Required(ErrorMessage = "الاسم بالكامل مطلوب")]
    [Display(Name = "الاسم بالكامل")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "يجب أن يكون الاسم بين 3 و 100 حرف")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "البريد الإلكتروني مطلوب")]
    [EmailAddress(ErrorMessage = "صيغة البريد الإلكتروني غير صحيحة")]
    [Display(Name = "البريد الإلكتروني")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "رقم الهاتف مطلوب")]
    [Phone(ErrorMessage = "صيغة رقم الهاتف غير صحيحة")]
    [RegularExpression(@"^01[0125][0-9]{8}$", ErrorMessage = "يرجى إدخال رقم هاتف مصري صحيح (مثال: 01012345678)")]
    [Display(Name = "رقم الهاتف")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "نوع الحساب مطلوب")]
    [Display(Name = "نوع الحساب")]
    public string Role { get; set; } = "Client"; // "Client" (عميل) or "Provider" (صنايعي)

    [Required(ErrorMessage = "كلمة المرور مطلوبة")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "يجب ألا تقل كلمة المرور عن 6 أحرف وأرقام")]
    [DataType(DataType.Password)]
    [Display(Name = "كلمة المرور")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "تأكيد كلمة المرور مطلوب")]
    [DataType(DataType.Password)]
    [Compare("Password", ErrorMessage = "كلمة المرور وتأكيدها غير متطابقين")]
    [Display(Name = "تأكيد كلمة المرور")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Display(Name = "المحافظة")]
    public string Governorate { get; set; } = "القاهرة";

    [Display(Name = "الحي / المنطقة")]
    public string District { get; set; } = string.Empty;

    [Display(Name = "العنوان بالتفصيل")]
    public string AddressDetails { get; set; } = string.Empty;

    // Technician / Provider specific registration fields
    [Display(Name = "التخصص المهني")]
    public int? ServiceId { get; set; }

    [Display(Name = "سنوات الخبرة")]
    [Range(0, 50, ErrorMessage = "سنوات الخبرة يجب أن تكون بين 0 و 50 عاماً")]
    public int YearsOfExperience { get; set; } = 1;
}
