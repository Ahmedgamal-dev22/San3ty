using FluentValidation;
using San3ty.Application.ViewModels.Technician;

namespace San3ty.Application.Validators.Technician;

public class IssueInvoiceValidator : AbstractValidator<IssueInvoiceViewModel>
{
    public IssueInvoiceValidator()
    {
        RuleFor(x => x.BookingId)
            .GreaterThan(0).WithMessage("معرف الحجز غير صحيح");

        RuleFor(x => x.RepairCost)
            .GreaterThanOrEqualTo(0).WithMessage("تكلفة الإصلاح والمصنعية لا يمكن أن تكون بالسالب")
            .LessThanOrEqualTo(50000).WithMessage("قيمة المصنعية لا يمكن أن تتجاوز 50,000 ج.م");

        RuleForEach(x => x.Items)
            .Where(item => !string.IsNullOrWhiteSpace(item.Description) || item.Amount > 0)
            .ChildRules(item =>
            {
                item.RuleFor(i => i.Description)
                    .NotEmpty().WithMessage("وصف البند في الفاتورة مطلوب");

                item.RuleFor(i => i.Amount)
                    .GreaterThan(0).WithMessage("مبلغ بند الفاتورة يجب أن يكون أكبر من صفر");
            });

        // Cross-property validation: total invoice must not be less than already paid deposits and extra costs
        RuleFor(x => x.DepositPaid)
            .Must((inv, deposit) => (inv.InspectionFee + inv.RepairCost + (inv.Items != null ? inv.Items.Where(i => i.Amount > 0).Sum(i => i.Amount) : 0)) >= (deposit + inv.ExtraCostPaid))
            .WithMessage("إجمالي الفاتورة لا يمكن أن يكون أقل من المبالغ المدفوعة مسبقاً (عربون الكشف والتكاليف الإضافية)");
    }
}
