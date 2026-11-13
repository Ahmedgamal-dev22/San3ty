using FluentValidation;
using San3ty.Application.ViewModels.Admin;

namespace San3ty.Application.Validators.Admin;

public class ReviewWithdrawalInputValidator : AbstractValidator<ReviewWithdrawalInputViewModel>
{
    public ReviewWithdrawalInputValidator()
    {
        RuleFor(x => x.WithdrawalRequestId)
            .GreaterThan(0).WithMessage("معرف طلب السحب غير صالح");

        RuleFor(x => x.Decision)
            .NotEmpty().WithMessage("يرجى تحديد القرار الإداري")
            .Must(d => string.Equals(d, "Approve", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(d, "Reject", StringComparison.OrdinalIgnoreCase))
            .WithMessage("القرار يجب أن يكون إما موافقة (Approve) أو رفض (Reject)");

        RuleFor(x => x.RejectionReason)
            .NotEmpty().WithMessage("يرجى كتابة سبب رفض طلب السحب")
            .When(x => string.Equals(x.Decision, "Reject", StringComparison.OrdinalIgnoreCase));
    }
}
