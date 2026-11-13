using FluentValidation;
using San3ty.Application.ViewModels.Customer;

namespace San3ty.Application.Validators.Customer;

public class SubmitComplaintValidator : AbstractValidator<SubmitComplaintViewModel>
{
    public SubmitComplaintValidator()
    {
        RuleFor(x => x.BookingId)
            .GreaterThan(0).WithMessage("معرف الحجز غير صالح");

        RuleFor(x => x.ComplaintType)
            .NotEmpty().WithMessage("نوع الشكوى مطلوب");

        RuleFor(x => x.Details)
            .NotEmpty().WithMessage("تفاصيل الشكوى مطلوبة")
            .MinimumLength(15).WithMessage("يرجى كتابة تفاصيل الشكوى بما لا يقل عن 15 حرفاً لتتمكن الإدارة من فحصها");

        RuleFor(x => x.ContactPhone)
            .NotEmpty().WithMessage("رقم هاتف المتابعة مطلوب")
            .Matches(@"^01[0125][0-9]{8}$").WithMessage("رقم الهاتف يجب أن يكون رقم محمول مصري صحيح يبدأ بـ 01 ويتكون من 11 رقماً");
    }
}
