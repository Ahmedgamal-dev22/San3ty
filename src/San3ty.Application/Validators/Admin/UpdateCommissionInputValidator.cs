using FluentValidation;
using San3ty.Application.ViewModels.Admin;

namespace San3ty.Application.Validators.Admin;

public class UpdateCommissionInputValidator : AbstractValidator<UpdateCommissionInputViewModel>
{
    public UpdateCommissionInputValidator()
    {
        RuleFor(x => x.NewCommissionPercentage)
            .InclusiveBetween(0m, 100m).WithMessage("نسبة العمولة يجب أن تكون بين 0% و 100%");
    }
}
