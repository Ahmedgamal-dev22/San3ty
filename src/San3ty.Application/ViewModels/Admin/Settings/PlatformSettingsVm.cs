using System.ComponentModel.DataAnnotations;

namespace San3ty.Application.ViewModels.Admin;

public class PlatformSettingsVm
{
    public decimal CurrentCommissionRate { get; set; } = 0.15m;
    public DateTime CommissionEffectiveFrom { get; set; }
    public List<AdminServiceItemVm> Services { get; set; } = [];
}

public class AdminServiceItemVm
{
    public int Id { get; set; }
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string IconName { get; set; } = string.Empty;
    public decimal InspectionFee { get; set; }
    public bool IsActive { get; set; }
    public int TechniciansCount { get; set; }
}

public class UpdateServiceFeeInputVm
{
    [Required]
    public int ServiceId { get; set; }

    [Required(ErrorMessage = "سعر المعاينة مطلوب")]
    [Range(0, 10000, ErrorMessage = "سعر المعاينة يجب أن يكون بين 0 و 10,000 ج.م")]
    public decimal InspectionFee { get; set; }

    public bool IsActive { get; set; } = true;
}

public class CreateServiceInputVm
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

public class UpdateCommissionInputVm
{
    [Required(ErrorMessage = "نسبة العمولة مطلوبة")]
    [Range(0, 100, ErrorMessage = "نسبة العمولة يجب أن تكون بين 0% و 100%")]
    public decimal NewCommissionPercentage { get; set; } = 15m;
}

