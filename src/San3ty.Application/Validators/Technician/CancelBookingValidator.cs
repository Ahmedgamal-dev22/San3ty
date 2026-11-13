using FluentValidation;
using San3ty.Application.ViewModels.Technician;

namespace San3ty.Application.Validators.Technician;

public class CancelBookingValidator : AbstractValidator<CancelBookingViewModel>
{
    public CancelBookingValidator()
    {
        RuleFor(x => x.BookingId)
            .GreaterThan(0).WithMessage("معرف الحجز غير صحيح");

        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("يرجى تحديد سبب الإلغاء")
            .MinimumLength(5).WithMessage("سبب الإلغاء يجب ألا يقل عن 5 أحرف لتوضيح الموقف للعميل");
    }
}
