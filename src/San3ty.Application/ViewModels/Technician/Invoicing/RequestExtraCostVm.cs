using System.ComponentModel.DataAnnotations;

namespace San3ty.Application.ViewModels.Technician;

public class RequestExtraCostViewModel
{
    public int BookingId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;

    [Required(ErrorMessage = "يرجى كتابة وصف دقيق للعطل الإضافي")]
    [Display(Name = "وصف العطل الإضافي")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "يرجى تحديد تكلفة العطل الإضافي")]
    [Range(10, 10000, ErrorMessage = "المبلغ يجب أن يكون بين 10 و 10,000 ج.م")]
    [Display(Name = "المبلغ المطلوب (ج.م)")]
    public decimal Amount { get; set; }

    [Display(Name = "رابط صورة العطل (اختياري)")]
    public string? ImageUrl { get; set; }
}
