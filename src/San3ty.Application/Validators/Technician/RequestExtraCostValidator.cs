using FluentValidation;
using San3ty.Application.ViewModels.Technician;

namespace San3ty.Application.Validators.Technician;

public class RequestExtraCostValidator : AbstractValidator<RequestExtraCostViewModel>
{
    public RequestExtraCostValidator()
    {
        RuleFor(x => x.BookingId)
            .GreaterThan(0).WithMessage("معرف الحجز غير صحيح");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("يرجى كتابة وصف دقيق للعطل الإضافي")
            .MinimumLength(5).WithMessage("وصف العطل الإضافي يجب ألا يقل عن 5 أحرف");

        RuleFor(x => x.Amount)
            .InclusiveBetween(10, 10000).WithMessage("المبلغ المطلوب يجب أن يكون بين 10 و 10,000 ج.م");
    }
}
