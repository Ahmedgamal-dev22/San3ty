using System.ComponentModel.DataAnnotations;

namespace San3ty.Application.ViewModels.Technician;

public class IssueInvoiceViewModel
{
    public int BookingId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;

    [Display(Name = "سعر الكشف الموحد")]
    public decimal InspectionFee { get; set; }

    [Required(ErrorMessage = "يرجى إدخال تكلفة الإصلاح والمصنعية")]
    [Range(0, 50000, ErrorMessage = "قيمة المصنعية غير صحيحة")]
    [Display(Name = "تكلفة الإصلاح والمصنعية (ج.م)")]
    public decimal RepairCost { get; set; }

    [Display(Name = "تكاليف إضافية مدفوعة سابقاً")]
    public decimal ExtraCostPaid { get; set; }

    [Display(Name = "عربون الكشف المدفوع")]
    public decimal DepositPaid { get; set; }

    [Display(Name = "ملاحظات فنية للعميل")]
    public string? TechnicalNotes { get; set; }

    public List<InvoiceItemInputViewModel> Items { get; set; } = [new InvoiceItemInputViewModel()];

    // Computed presentation properties
    public decimal CommissionRate => 0.15m;
}
