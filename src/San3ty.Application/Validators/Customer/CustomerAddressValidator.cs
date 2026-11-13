using FluentValidation;
using San3ty.Application.ViewModels.Customer;

namespace San3ty.Application.Validators.Customer;

public class CustomerAddressValidator : AbstractValidator<CustomerAddressViewModel>
{
    public CustomerAddressValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("تسمية العنوان مطلوبة (مثل: المنزل، العمل)");

        RuleFor(x => x.Governorate)
            .NotEmpty().WithMessage("المحافظة مطلوبة");

        RuleFor(x => x.District)
            .NotEmpty().WithMessage("المنطقة مطلوبة");

        RuleFor(x => x.StreetDetails)
            .NotEmpty().WithMessage("تفاصيل العنوان ورقم العمارة والشارع مطلوبة")
            .MinimumLength(5).WithMessage("تفاصيل الشارع يجب ألا تقل عن 5 أحرف");
    }
}
