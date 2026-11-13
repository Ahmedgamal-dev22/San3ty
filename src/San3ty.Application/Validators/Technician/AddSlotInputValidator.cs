using FluentValidation;
using San3ty.Application.ViewModels.Technician;
using San3ty.Domain.Enums;

namespace San3ty.Application.Validators.Technician;

public class AddSlotInputValidator : AbstractValidator<AddSlotInputViewModel>
{
    public AddSlotInputValidator()
    {
        RuleFor(x => x.StartTime)
            .GreaterThan(DateTime.UtcNow).WithMessage("وقت بدء الفترة يجب أن يكون في المستقبل");

        // Cross-property comparison
        RuleFor(x => x.EndTime)
            .GreaterThan(x => x.StartTime).WithMessage("وقت انتهاء الفترة يجب أن يكون بعد وقت البدء");

        // Conditional validation using When
        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("يرجى كتابة سبب الحجب عند تحديد الفترة كغير متاحة")
            .When(x => x.SlotType == SlotType.Blocked);
    }
}
