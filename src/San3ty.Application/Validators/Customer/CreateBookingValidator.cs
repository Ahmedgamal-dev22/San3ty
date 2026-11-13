using FluentValidation;
using San3ty.Application.ViewModels.Customer;

namespace San3ty.Application.Validators.Customer;

public class CreateBookingValidator : AbstractValidator<CreateBookingViewModel>
{
    public CreateBookingValidator()
    {
        RuleFor(x => x.TechnicianId)
            .GreaterThan(0).WithMessage("معرف الفني غير صالح");

        RuleFor(x => x.PreferredDate)
            .GreaterThan(DateTime.UtcNow).WithMessage("موعد الزيارة المطلوب يجب أن يكون في المستقبل");

        RuleFor(x => x.ProblemDescription)
            .NotEmpty().WithMessage("وصف المشكلة مطلوب لمساعدة الفني")
            .MinimumLength(10).WithMessage("يرجى كتابة وصف واضح للمشكلة بما لا يقل عن 10 أحرف");

        RuleFor(x => x.Governorate)
            .NotEmpty().WithMessage("المحافظة مطلوبة");

        RuleFor(x => x.District)
            .NotEmpty().WithMessage("المنطقة / الحي مطلوب");

        RuleFor(x => x.AddressDetails)
            .NotEmpty().WithMessage("تفاصيل العنوان ورقم العمارة والشقة مطلوبة")
            .MinimumLength(5).WithMessage("تفاصيل العنوان يجب ألا تقل عن 5 أحرف");
    }
}
