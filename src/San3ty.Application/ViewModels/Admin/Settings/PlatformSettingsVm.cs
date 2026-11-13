using System.ComponentModel.DataAnnotations;

namespace San3ty.Application.ViewModels.Admin;

public class PlatformSettingsViewModel
{
    public decimal CurrentCommissionRate { get; set; } = 0.15m;
    public DateTime CommissionEffectiveFrom { get; set; }
    public List<AdminServiceItemViewModel> Services { get; set; } = [];
}

public class AdminServiceItemViewModel
{
    public int Id { get; set; }
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string IconName { get; set; } = string.Empty;
    public decimal InspectionFee { get; set; }
    public bool IsActive { get; set; }
    public int TechniciansCount { get; set; }
}

public class UpdateServiceFeeInputViewModel
{
    [Required]
    public int ServiceId { get; set; }

    [Required(ErrorMessage = "سعر المعاينة مطلوب")]
    [Range(0, 10000, ErrorMessage = "سعر المعاينة يجب أن يكون بين 0 و 10,000 ج.م")]
    public decimal InspectionFee { get; set; }

    public bool IsActive { get; set; } = true;
}

public class CreateServiceInputViewModel
{
    [Required(ErrorMessage = "اسم الخدمة بالعربية مطلوب")]
    public string NameAr { get; set; } = string.Empty;

    [Required(ErrorMessage = "اسم الخدمة بالإنجليزية مطلوب")]
    public string NameEn { get; set; } = string.Empty;

    [Required(ErrorMessage = "اسم الأيقونة مطلوب")]
    public string IconName { get; set; } = "build";

    [Required(ErrorMessage = "سعر المعاينة القياسي الموحد مطلوب")]
    [Range(0, 10000, ErrorMessage = "سعر المعاينة يجب أن يكون بين 0 و 10,000 ج.م")]
    public decimal InspectionFee { get; set; } = 150m;
}

public class UpdateCommissionInputViewModel
{
    [Required(ErrorMessage = "نسبة العمولة مطلوبة")]
    [Range(0, 100, ErrorMessage = "نسبة العمولة يجب أن تكون بين 0% و 100%")]
    public decimal NewCommissionPercentage { get; set; } = 15m;
}

