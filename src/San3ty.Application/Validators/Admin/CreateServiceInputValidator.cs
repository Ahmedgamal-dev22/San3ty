using FluentValidation;
using San3ty.Application.ViewModels.Admin;

namespace San3ty.Application.Validators.Admin;

public class CreateServiceInputValidator : AbstractValidator<CreateServiceInputViewModel>
{
    public CreateServiceInputValidator()
    {
        RuleFor(x => x.NameAr)
            .NotEmpty().WithMessage("اسم الخدمة بالعربية مطلوب")
            .MinimumLength(3).WithMessage("اسم الخدمة بالعربية يجب ألا يقل عن 3 أحرف");

        RuleFor(x => x.NameEn)
            .NotEmpty().WithMessage("اسم الخدمة بالإنجليزية مطلوب")
            .MinimumLength(3).WithMessage("اسم الخدمة بالإنجليزية يجب ألا يقل عن 3 أحرف");

        RuleFor(x => x.IconName)
            .NotEmpty().WithMessage("اسم أيقونة الخدمة مطلوب");

        RuleFor(x => x.InspectionFee)
            .InclusiveBetween(0m, 10000m).WithMessage("سعر المعاينة القياسي يجب أن يكون بين 0 و 10,000 ج.م");
    }
}
