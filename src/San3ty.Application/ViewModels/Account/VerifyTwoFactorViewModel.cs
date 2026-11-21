using System.ComponentModel.DataAnnotations;

namespace San3ty.Application.ViewModels.Account;

/// <summary>
/// نموذج التحقق بخطوتين عبر إدخال رمز التحقق المؤقت (OTP)
/// </summary>
public class VerifyTwoFactorViewModel
{
    [Required(ErrorMessage = "يرجى إدخال رمز التحقق OTP")]
    [Display(Name = "رمز التحقق OTP")]
    [StringLength(7, MinimumLength = 6, ErrorMessage = "رمز التحقق يجب أن يتكون من 6 أرقام")]
    public string Code { get; set; } = string.Empty;

    public bool RememberMe { get; set; }

    [Display(Name = "تذكر هذا المتصفح")]
    public bool RememberBrowser { get; set; }

    public string? ReturnUrl { get; set; }

    public string? SimulatedCode { get; set; }
}
