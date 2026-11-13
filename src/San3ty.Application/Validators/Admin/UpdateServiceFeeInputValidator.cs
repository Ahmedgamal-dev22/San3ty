using FluentValidation;
using San3ty.Application.ViewModels.Admin;

namespace San3ty.Application.Validators.Admin;

public class UpdateServiceFeeInputValidator : AbstractValidator<UpdateServiceFeeInputViewModel>
{
    public UpdateServiceFeeInputValidator()
    {
        RuleFor(x => x.ServiceId)
            .GreaterThan(0).WithMessage("معرف الخدمة غير صالح");

        RuleFor(x => x.InspectionFee)
            .InclusiveBetween(0m, 10000m).WithMessage("سعر المعاينة يجب أن يكون بين 0 و 10,000 ج.م");
    }
}
