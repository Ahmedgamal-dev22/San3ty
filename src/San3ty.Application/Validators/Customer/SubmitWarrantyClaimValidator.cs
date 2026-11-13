using FluentValidation;
using San3ty.Application.ViewModels.Customer;

namespace San3ty.Application.Validators.Customer;

public class SubmitWarrantyClaimValidator : AbstractValidator<SubmitWarrantyClaimViewModel>
{
    public SubmitWarrantyClaimValidator()
    {
        RuleFor(x => x.InvoiceItemId)
            .GreaterThan(0).WithMessage("معرف بند الفاتورة غير صالح");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("يرجى وصف المشكلة التي تكررت خلال فترة الضمان")
            .MinimumLength(10).WithMessage("يرجى كتابة تفاصيل المشكلة بما لا يقل عن 10 أحرف");
    }
}
