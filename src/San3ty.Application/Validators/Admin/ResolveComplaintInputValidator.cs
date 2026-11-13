using FluentValidation;
using San3ty.Application.ViewModels.Admin;

namespace San3ty.Application.Validators.Admin;

public class ResolveComplaintInputValidator : AbstractValidator<ResolveComplaintInputViewModel>
{
    public ResolveComplaintInputValidator()
    {
        RuleFor(x => x.ComplaintId)
            .GreaterThan(0).WithMessage("معرف الشكوى غير صالح");

        RuleFor(x => x.AdminNotes)
            .NotEmpty().WithMessage("ملاحظات وتفاصيل القرار الإداري مطلوبة")
            .MinimumLength(10).WithMessage("يرجى كتابة ملاحظات القرار الإداري بما لا يقل عن 10 أحرف");
    }
}
