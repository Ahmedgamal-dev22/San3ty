using FluentValidation;
using San3ty.Application.ViewModels.Technician;

namespace San3ty.Application.Validators.Technician;

public class CreateTechnicianValidator : AbstractValidator<CreateTechnicianViewModel>
{
    public CreateTechnicianValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("اسم الفني بالكامل مطلوب")
            .Length(3, 100).WithMessage("الاسم يجب أن يكون بين 3 و 100 حرف");

        RuleFor(x => x.PhoneNumber)
            .NotEmpty().WithMessage("رقم الهاتف مطلوب")
            .Matches(@"^01[0125][0-9]{8}$").WithMessage("رقم الهاتف يجب أن يكون رقم محمول مصري صحيح يبدأ بـ 01 ومكون من 11 رقماً");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("البريد الإلكتروني مطلوب")
            .EmailAddress().WithMessage("صيغة البريد الإلكتروني غير صحيحة");

        RuleFor(x => x.ServiceId)
            .GreaterThan(0).WithMessage("يرجى اختيار التخصص المهني");

        RuleFor(x => x.YearsOfExperience)
            .InclusiveBetween(1, 50).WithMessage("سنوات الخبرة يجب أن تكون بين 1 و 50 سنة");

        RuleFor(x => x.Bio)
            .NotEmpty().WithMessage("النبذة المهنية مطلوبة")
            .MinimumLength(10).WithMessage("النبذة المهنية يجب ألا تقل عن 10 أحرف لتوضيح خبرات الفني");

        RuleFor(x => x.Governorate)
            .NotEmpty().WithMessage("المحافظة الرئيسية مطلوبة");

        RuleFor(x => x.District)
            .NotEmpty().WithMessage("المنطقة / الحي مطلوب");
    }
}
