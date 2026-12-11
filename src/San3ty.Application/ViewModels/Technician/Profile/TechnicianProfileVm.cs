using System.ComponentModel.DataAnnotations;
using San3ty.Domain.Enums;

namespace San3ty.Application.ViewModels.Technician;

public class TechnicianDocumentViewModel
{
    public int Id { get; set; }
    public DocumentType DocumentType { get; set; }
    public string FileUrl { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; }
    public DocReviewStatus ReviewStatus { get; set; }
    public string? ReviewNote { get; set; }
}

public class TechnicianProfileViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "الاسم بالكامل مطلوب")]
    [Display(Name = "الاسم بالكامل")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "رقم الهاتف مطلوب")]
    [Display(Name = "رقم الهاتف")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "البريد الإلكتروني مطلوب")]
    [EmailAddress]
    [Display(Name = "البريد الإلكتروني")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "التخصص")]
    public string ServiceName { get; set; } = string.Empty;

    [Display(Name = "سعر الكشف الموحد")]
    public decimal InspectionFee { get; set; } // Read-only per REQ-8.6

    [Required(ErrorMessage = "سنوات الخبرة مطلوبة")]
    [Range(1, 50, ErrorMessage = "سنوات الخبرة يجب أن تكون بين 1 و 50")]
    [Display(Name = "سنوات الخبرة")]
    public int YearsOfExperience { get; set; }

    [Required(ErrorMessage = "النبذة المهنية مطلوبة")]
    [Display(Name = "النبذة المهنية")]
    public string Bio { get; set; } = string.Empty;

    [Display(Name = "رابط الصورة الشخصية")]
    public string ProfilePhotoUrl { get; set; } = string.Empty;

    public List<ServiceAreaViewModel> ServiceAreas { get; set; } = [];
    public List<TechnicianDocumentViewModel> Documents { get; set; } = [];

    // New area input
    public string? NewAreaGovernorate { get; set; }
    public string? NewAreaDistrict { get; set; }
}
