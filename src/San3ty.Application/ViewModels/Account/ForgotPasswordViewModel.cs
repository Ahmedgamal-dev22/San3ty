using System.ComponentModel.DataAnnotations;

namespace San3ty.Application.ViewModels.Account;

/// <summary>
/// نموذج طلب استرجاع كلمة المرور عبر إرسال رابط إعادة التعيين
/// </summary>
public class ForgotPasswordViewModel
{
    [Required(ErrorMessage = "يرجى إدخال البريد الإلكتروني")]
    [EmailAddress(ErrorMessage = "صيغة البريد الإلكتروني غير صالحة")]
    [Display(Name = "البريد الإلكتروني")]
    public string Email { get; set; } = string.Empty;
}
