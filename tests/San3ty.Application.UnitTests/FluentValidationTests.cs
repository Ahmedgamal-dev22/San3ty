using FluentValidation.TestHelper;
using San3ty.Application.Validators.Admin;
using San3ty.Application.Validators.Customer;
using San3ty.Application.Validators.Technician;
using San3ty.Application.ViewModels.Admin;
using San3ty.Application.ViewModels.Customer;
using San3ty.Application.ViewModels.Technician;
using San3ty.Domain.Enums;
using Xunit;

namespace San3ty.Application.UnitTests;

public class FluentValidationTests
{
    // =========================================================================
    // 1. Technician Module Validators
    // =========================================================================

    [Fact]
    public void CreateTechnicianValidator_ShouldHaveErrors_WhenModelIsInvalid()
    {
        var validator = new CreateTechnicianValidator();
        var model = new CreateTechnicianViewModel
        {
            FullName = "",
            PhoneNumber = "12345",
            Email = "invalid-email",
            ServiceId = 0,
            YearsOfExperience = -1
        };

        var result = validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.FullName);
        result.ShouldHaveValidationErrorFor(x => x.PhoneNumber);
        result.ShouldHaveValidationErrorFor(x => x.Email);
        result.ShouldHaveValidationErrorFor(x => x.ServiceId);
        result.ShouldHaveValidationErrorFor(x => x.YearsOfExperience);
    }

    [Fact]
    public void CreateTechnicianValidator_ShouldPass_WhenModelIsValid()
    {
        var validator = new CreateTechnicianValidator();
        var model = new CreateTechnicianViewModel
        {
            FullName = "أحمد محمد محمود",
            PhoneNumber = "01012345678",
            Email = "ahmed.tech@san3ty.eg",
            ServiceId = 1,
            YearsOfExperience = 5,
            Bio = "فني سباكة معتمد وخبرة عملية"
        };

        var result = validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void IssueInvoiceValidator_CrossPropertyCheck_ShouldFail_WhenDepositExceedsTotal()
    {
        var validator = new IssueInvoiceValidator();
        var model = new IssueInvoiceViewModel
        {
            BookingId = 1,
            InspectionFee = 100m,
            RepairCost = 50m,
            DepositPaid = 200m // 200 > 150 (Deposit > Total)
        };

        var result = validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.DepositPaid);
    }

    [Fact]
    public void AddSlotInputValidator_ConditionalAndCrossProperty_ShouldWork()
    {
        var validator = new AddSlotInputValidator();

        // 1. EndTime before StartTime should fail
        var model1 = new AddSlotInputViewModel
        {
            StartTime = DateTime.UtcNow.AddDays(1).AddHours(2),
            EndTime = DateTime.UtcNow.AddDays(1).AddHours(1),
            SlotType = SlotType.Available
        };
        var res1 = validator.TestValidate(model1);
        res1.ShouldHaveValidationErrorFor(x => x.EndTime);

        // 2. Blocked slot without reason should fail
        var model2 = new AddSlotInputViewModel
        {
            StartTime = DateTime.UtcNow.AddDays(1).AddHours(1),
            EndTime = DateTime.UtcNow.AddDays(1).AddHours(2),
            SlotType = SlotType.Blocked,
            Reason = ""
        };
        var res2 = validator.TestValidate(model2);
        res2.ShouldHaveValidationErrorFor(x => x.Reason);
    }

    // =========================================================================
    // 2. Customer Module Validators
    // =========================================================================

    [Fact]
    public void CreateBookingValidator_PastDate_ShouldFail()
    {
        var validator = new CreateBookingValidator();
        var model = new CreateBookingViewModel
        {
            TechnicianId = 1,
            PreferredDate = DateTime.UtcNow.AddDays(-1), // in past
            ProblemDescription = "تسريب مياه في الصنبور",
            Governorate = "القاهرة",
            District = "مدينة نصر",
            AddressDetails = "عمارة 15 شارع النصر"
        };

        var result = validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.PreferredDate);
    }

    [Fact]
    public void SubmitComplaintValidator_EgyptianPhoneRegex_ShouldValidate()
    {
        var validator = new SubmitComplaintValidator();

        // Invalid phone
        var badModel = new SubmitComplaintViewModel
        {
            BookingId = 1,
            ComplaintType = "تأخير",
            Details = "تفاصيل المشكلة والشكوى كاملة بأكثر من خمسة عشر حرفا",
            ContactPhone = "01999999999" // 019 not valid Egyptian prefix
        };
        var badRes = validator.TestValidate(badModel);
        badRes.ShouldHaveValidationErrorFor(x => x.ContactPhone);

        // Valid phone
        var goodModel = new SubmitComplaintViewModel
        {
            BookingId = 1,
            ComplaintType = "تأخير",
            Details = "تفاصيل المشكلة والشكوى كاملة بأكثر من خمسة عشر حرفا",
            ContactPhone = "01123456789"
        };
        var goodRes = validator.TestValidate(goodModel);
        goodRes.ShouldNotHaveValidationErrorFor(x => x.ContactPhone);
    }

    [Fact]
    public void SubmitReviewValidator_RatingRange_ShouldEnforceBetween1And5()
    {
        var validator = new SubmitReviewValidator();

        var resLow = validator.TestValidate(new SubmitReviewViewModel { BookingId = 1, Rating = 0 });
        resLow.ShouldHaveValidationErrorFor(x => x.Rating);

        var resHigh = validator.TestValidate(new SubmitReviewViewModel { BookingId = 1, Rating = 6 });
        resHigh.ShouldHaveValidationErrorFor(x => x.Rating);

        var resValid = validator.TestValidate(new SubmitReviewViewModel { BookingId = 1, Rating = 5 });
        resValid.ShouldNotHaveValidationErrorFor(x => x.Rating);
    }

    // =========================================================================
    // 3. Admin Module Validators
    // =========================================================================

    [Fact]
    public void VerifyTechnicianInputValidator_RejectionRequiresReviewNote()
    {
        var validator = new VerifyTechnicianInputValidator();

        // Reject without note -> fail
        var rejectWithoutNote = new VerifyTechnicianInputViewModel
        {
            TechnicianId = 1,
            Decision = "Reject",
            ReviewNote = ""
        };
        var res1 = validator.TestValidate(rejectWithoutNote);
        res1.ShouldHaveValidationErrorFor(x => x.ReviewNote);

        // Approve without note -> pass
        var approveWithoutNote = new VerifyTechnicianInputViewModel
        {
            TechnicianId = 1,
            Decision = "Approve",
            ReviewNote = ""
        };
        var res2 = validator.TestValidate(approveWithoutNote);
        res2.ShouldNotHaveValidationErrorFor(x => x.ReviewNote);
    }

    [Fact]
    public void ReviewWithdrawalInputValidator_RejectionRequiresReason()
    {
        var validator = new ReviewWithdrawalInputValidator();

        // Reject without reason -> fail
        var rejectWithoutReason = new ReviewWithdrawalInputViewModel
        {
            WithdrawalRequestId = 1,
            Decision = "Reject",
            RejectionReason = null
        };
        var res1 = validator.TestValidate(rejectWithoutReason);
        res1.ShouldHaveValidationErrorFor(x => x.RejectionReason);

        // Approve without reason -> pass
        var approve = new ReviewWithdrawalInputViewModel
        {
            WithdrawalRequestId = 1,
            Decision = "Approve",
            RejectionReason = null
        };
        var res2 = validator.TestValidate(approve);
        res2.ShouldNotHaveValidationErrorFor(x => x.RejectionReason);
    }

    [Fact]
    public void UserStatusChangeInputValidator_SuspensionRequiresReason()
    {
        var validator = new UserStatusChangeInputValidator();

        // Suspend without reason -> fail
        var suspendWithoutReason = new UserStatusChangeInputViewModel
        {
            UserId = 1,
            NewStatus = AccountStatus.Suspended,
            Reason = ""
        };
        var res1 = validator.TestValidate(suspendWithoutReason);
        res1.ShouldHaveValidationErrorFor(x => x.Reason);

        // Activate without reason -> pass
        var activate = new UserStatusChangeInputViewModel
        {
            UserId = 1,
            NewStatus = AccountStatus.Active,
            Reason = ""
        };
        var res2 = validator.TestValidate(activate);
        res2.ShouldNotHaveValidationErrorFor(x => x.Reason);
    }

    [Fact]
    public void UpdateCommissionInputValidator_ShouldEnforce0To100()
    {
        var validator = new UpdateCommissionInputValidator();

        var resLow = validator.TestValidate(new UpdateCommissionInputViewModel { NewCommissionPercentage = -5 });
        resLow.ShouldHaveValidationErrorFor(x => x.NewCommissionPercentage);

        var resHigh = validator.TestValidate(new UpdateCommissionInputViewModel { NewCommissionPercentage = 105 });
        resHigh.ShouldHaveValidationErrorFor(x => x.NewCommissionPercentage);

        var resValid = validator.TestValidate(new UpdateCommissionInputViewModel { NewCommissionPercentage = 15 });
        resValid.ShouldNotHaveValidationErrorFor(x => x.NewCommissionPercentage);
    }
}
