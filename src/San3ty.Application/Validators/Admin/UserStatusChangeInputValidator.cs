using FluentValidation;
using San3ty.Application.ViewModels.Admin;
using San3ty.Domain.Enums;

namespace San3ty.Application.Validators.Admin;

public class UserStatusChangeInputValidator : AbstractValidator<UserStatusChangeInputViewModel>
{
    public UserStatusChangeInputValidator()
    {
        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("معرف المستخدم غير صالح");

        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("يرجى كتابة سبب إيقاف الحساب")
            .When(x => x.NewStatus == AccountStatus.Suspended);
    }
}
