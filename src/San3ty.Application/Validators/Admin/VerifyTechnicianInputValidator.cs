using FluentValidation;
using San3ty.Application.ViewModels.Admin;

namespace San3ty.Application.Validators.Admin;

public class VerifyTechnicianInputValidator : AbstractValidator<VerifyTechnicianInputViewModel>
{
    public VerifyTechnicianInputValidator()
    {
        RuleFor(x => x.TechnicianId)
            .GreaterThan(0).WithMessage("معرف الفني غير صالح");

        RuleFor(x => x.Decision)
            .NotEmpty().WithMessage("يرجى تحديد القرار الإداري")
            .Must(d => string.Equals(d, "Approve", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(d, "Reject", StringComparison.OrdinalIgnoreCase))
            .WithMessage("القرار يجب أن يكون إما اعتماد (Approve) أو رفض (Reject)");

        RuleFor(x => x.ReviewNote)
            .NotEmpty().WithMessage("يرجى كتابة سبب الرفض في الملاحظات")
            .When(x => string.Equals(x.Decision, "Reject", StringComparison.OrdinalIgnoreCase));
    }
}
