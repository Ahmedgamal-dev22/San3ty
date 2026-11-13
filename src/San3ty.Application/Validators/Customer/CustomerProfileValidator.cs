using FluentValidation;
using San3ty.Application.ViewModels.Customer;

namespace San3ty.Application.Validators.Customer;

public class CustomerProfileValidator : AbstractValidator<CustomerProfileViewModel>
{
    public CustomerProfileValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("الاسم بالكامل مطلوب")
            .MinimumLength(3).WithMessage("الاسم يجب ألا يقل عن 3 أحرف");

        RuleFor(x => x.PhoneNumber)
            .NotEmpty().WithMessage("رقم الهاتف مطلوب")
            .Matches(@"^01[0125][0-9]{8}$").WithMessage("رقم الهاتف يجب أن يكون رقم محمول مصري صحيح يتكون من 11 رقماً");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("البريد الإلكتروني مطلوب")
            .EmailAddress().WithMessage("صيغة البريد الإلكتروني غير صحيحة");

        RuleFor(x => x.Governorate)
            .NotEmpty().WithMessage("المحافظة الرئيسية مطلوبة");

        RuleFor(x => x.District)
            .NotEmpty().WithMessage("المنطقة / الحي مطلوب");
    }
}
