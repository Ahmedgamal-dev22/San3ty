using System.ComponentModel.DataAnnotations;

namespace San3ty.Application.ViewModels.Technician;

public class CreateTechnicianViewModel
{
    [Required(ErrorMessage = "اسم الفني بالكامل مطلوب")]
    [Display(Name = "الاسم بالكامل")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "رقم الهاتف مطلوب")]
    [Display(Name = "رقم الهاتف")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "البريد الإلكتروني مطلوب")]
    [EmailAddress(ErrorMessage = "صيغة البريد الإلكتروني غير صحيحة")]
    [Display(Name = "البريد الإلكتروني")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "يرجى اختيار التخصص")]
    [Display(Name = "التخصص")]
    public int ServiceId { get; set; }

    [Required(ErrorMessage = "سنوات الخبرة مطلوبة")]
    [Range(1, 50, ErrorMessage = "سنوات الخبرة يجب أن تكون بين 1 و 50 سنة")]
    [Display(Name = "سنوات الخبرة")]
    public int YearsOfExperience { get; set; } = 5;

    [Required(ErrorMessage = "النبذة المهنية مطلوبة")]
    [Display(Name = "النبذة المهنية")]
    public string Bio { get; set; } = string.Empty;

    [Display(Name = "رابط الصورة الشخصية")]
    public string? ProfilePhotoUrl { get; set; }

    [Required(ErrorMessage = "المحافظة الرئيسية مطلوبة")]
    [Display(Name = "المحافظة الرئيسية")]
    public string Governorate { get; set; } = "القاهرة";

    [Required(ErrorMessage = "الحي / المنطقة الرئيسية مطلوبة")]
    [Display(Name = "المنطقة / الحي")]
    public string District { get; set; } = "مدينة نصر";
}
