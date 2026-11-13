using FluentValidation;
using San3ty.Application.ViewModels.Technician;

namespace San3ty.Application.Validators.Technician;

public class TechnicianProfileValidator : AbstractValidator<TechnicianProfileViewModel>
{
    public TechnicianProfileValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("الاسم بالكامل مطلوب")
            .Length(3, 100).WithMessage("الاسم يجب أن يكون بين 3 و 100 حرف");

        RuleFor(x => x.PhoneNumber)
            .NotEmpty().WithMessage("رقم الهاتف مطلوب")
            .Matches(@"^01[0125][0-9]{8}$").WithMessage("رقم الهاتف يجب أن يكون رقم محمول مصري صحيح يبدأ بـ 01");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("البريد الإلكتروني مطلوب")
            .EmailAddress().WithMessage("صيغة البريد الإلكتروني غير صحيحة");

        RuleFor(x => x.YearsOfExperience)
            .InclusiveBetween(1, 50).WithMessage("سنوات الخبرة يجب أن تكون بين 1 و 50 سنة");

        RuleFor(x => x.Bio)
            .NotEmpty().WithMessage("النبذة المهنية مطلوبة")
            .MinimumLength(10).WithMessage("النبذة المهنية يجب ألا تقل عن 10 أحرف");
    }
}
