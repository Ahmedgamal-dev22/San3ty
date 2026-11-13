using FluentValidation;
using San3ty.Application.ViewModels.Customer;

namespace San3ty.Application.Validators.Customer;

public class SubmitReviewValidator : AbstractValidator<SubmitReviewViewModel>
{
    public SubmitReviewValidator()
    {
        RuleFor(x => x.BookingId)
            .GreaterThan(0).WithMessage("معرف الحجز غير صالح");

        RuleFor(x => x.Rating)
            .InclusiveBetween(1, 5).WithMessage("التقييم يجب أن يكون بين 1 و 5 نجوم");

        RuleFor(x => x.Comment)
            .MaximumLength(500).WithMessage("التعليق يجب ألا يتجاوز 500 حرف")
            .When(x => !string.IsNullOrEmpty(x.Comment));
    }
}
