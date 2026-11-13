using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using San3ty.Application.Interfaces.Admin;
using San3ty.Application.ViewModels.Admin;
using San3ty.Domain.Enums;
using San3ty.Web.Resources;

namespace San3ty.Web.Controllers;

/// <summary>
/// Controller for the Central Administration Portal.
/// Manages verification, dispute resolution, financial withdrawals, user governance, and catalog configurations.
/// </summary>
public class AdminController(
    IAdminDashboardService dashboardService,
    IAdminTechnicianService technicianService,
    IAdminComplaintService complaintService,
    IAdminFinancialService financialService,
    IAdminUserService userService,
    IAdminSettingsService settingsService,
    IStringLocalizer<SharedResource> localizer,
    IValidator<VerifyTechnicianInputViewModel>? verifyTechnicianValidator = null,
    IValidator<ResolveComplaintInputViewModel>? resolveComplaintValidator = null,
    IValidator<ReviewWithdrawalInputViewModel>? reviewWithdrawalValidator = null,
    IValidator<UserStatusChangeInputViewModel>? userStatusChangeValidator = null,
    IValidator<UpdateServiceFeeInputViewModel>? updateServiceFeeValidator = null,
    IValidator<CreateServiceInputViewModel>? createServiceValidator = null,
    IValidator<UpdateCommissionInputViewModel>? updateCommissionValidator = null) : Controller
{
    private const int DefaultAdminId = 1;

    // =========================================================================
    // 1. Dashboard
    // =========================================================================
    [HttpGet]
    public async Task<IActionResult> Dashboard()
    {
        var vm = await dashboardService.GetDashboardDataAsync();
        return View(vm);
    }

    // =========================================================================
    // 2. Technician Verification
    // =========================================================================
    [HttpGet]
    public async Task<IActionResult> Technicians(VerificationStatus? status, string? searchTerm, string? sortBy, bool isAscending = false)
    {
        var vm = await technicianService.GetTechniciansListAsync(status, searchTerm, sortBy, isAscending);
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> TechnicianDetails(int id)
    {
        var vm = await technicianService.GetTechnicianDetailsAsync(id);
        if (vm == null)
        {
            TempData["ErrorMessage"] = "لم يتم العثور على الفني المطلوب";
            return RedirectToAction(nameof(Technicians));
        }
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyTechnician(VerifyTechnicianInputViewModel model)
    {
        if (verifyTechnicianValidator != null)
        {
            var result = verifyTechnicianValidator.Validate(model);
            if (!result.IsValid)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
        }

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage ?? "بيانات القرار الإداري غير مكتملة";
            return RedirectToAction(nameof(Technicians));
        }

        var success = await technicianService.VerifyTechnicianAsync(model, DefaultAdminId);
        if (success)
        {
            TempData["SuccessMessage"] = string.Equals(model.Decision, "Approve", StringComparison.OrdinalIgnoreCase)
                ? localizer["Msg_TechVerified"].Value
                : localizer["Msg_TechRejected"].Value;
        }
        else
        {
            TempData["ErrorMessage"] = "تعذر تنفيذ القرار الإداري، تأكد من وجود الفني";
        }

        return RedirectToAction(nameof(Technicians));
    }

    // =========================================================================
    // 3. Complaints & Disputes Management
    // =========================================================================
    [HttpGet]
    public async Task<IActionResult> Complaints(ComplaintStatus? status)
    {
        var vm = await complaintService.GetComplaintsListAsync(status);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResolveComplaint(ResolveComplaintInputViewModel model)
    {
        if (resolveComplaintValidator != null)
        {
            var result = resolveComplaintValidator.Validate(model);
            if (!result.IsValid)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
        }

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage ?? "يرجى استيفاء كافة بيانات القرار الإداري وملاحظات الحل";
            return RedirectToAction(nameof(Complaints));
        }

        var success = await complaintService.ResolveComplaintAsync(model, DefaultAdminId);
        if (success)
        {
            TempData["SuccessMessage"] = localizer["Msg_ComplaintResolved"].Value;
        }
        else
        {
            TempData["ErrorMessage"] = "تعذر فض الشكوى، تأكد من صحة رقم الشكوى";
        }

        return RedirectToAction(nameof(Complaints));
    }

    // =========================================================================
    // 4. Financial & Withdrawals Management
    // =========================================================================
    [HttpGet]
    public async Task<IActionResult> Withdrawals(WithdrawalStatus? status)
    {
        var vm = await financialService.GetWithdrawalsListAsync(status);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewWithdrawal(ReviewWithdrawalInputViewModel model)
    {
        if (reviewWithdrawalValidator != null)
        {
            var result = reviewWithdrawalValidator.Validate(model);
            if (!result.IsValid)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
        }

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage ?? "بيانات مراجعة طلب السحب غير صحيحة";
            return RedirectToAction(nameof(Withdrawals));
        }

        var success = await financialService.ReviewWithdrawalAsync(model, DefaultAdminId);
        if (success)
        {
            TempData["SuccessMessage"] = string.Equals(model.Decision, "Approve", StringComparison.OrdinalIgnoreCase)
                ? localizer["Msg_WithdrawalApproved"].Value
                : localizer["Msg_WithdrawalRejected"].Value;
        }
        else
        {
            TempData["ErrorMessage"] = "تعذر تنفيذ العملية: تأكد أن رصيد المحفظة يغطي المبلغ المطلوب";
        }

        return RedirectToAction(nameof(Withdrawals));
    }

    // =========================================================================
    // 5. User & Suspension Management
    // =========================================================================
    [HttpGet]
    public async Task<IActionResult> Users(string? search, string? role, AccountStatus? status, string? sortBy = "date", bool isAscending = false)
    {
        var vm = await userService.GetUsersListAsync(search, role, status, sortBy, isAscending);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeUserStatus(UserStatusChangeInputViewModel model)
    {
        if (userStatusChangeValidator != null)
        {
            var result = userStatusChangeValidator.Validate(model);
            if (!result.IsValid)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
        }

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage ?? "بيانات تعديل الحالة غير مكتملة";
            return RedirectToAction(nameof(Users));
        }

        var success = await userService.ChangeUserStatusAsync(model, DefaultAdminId);
        if (success)
        {
            TempData["SuccessMessage"] = localizer["Msg_UserStatusChanged"].Value;
        }
        else
        {
            TempData["ErrorMessage"] = "تعذر تعديل حالة المستخدم";
        }

        return RedirectToAction(nameof(Users));
    }

    // =========================================================================
    // 6. Platform & Service Catalog Settings
    // =========================================================================
    [HttpGet]
    public async Task<IActionResult> Settings()
    {
        var vm = await settingsService.GetPlatformSettingsAsync();
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateServiceFee(UpdateServiceFeeInputViewModel model)
    {
        if (updateServiceFeeValidator != null)
        {
            var result = updateServiceFeeValidator.Validate(model);
            if (!result.IsValid)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
        }

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage ?? "بيانات تحديث رسم المعاينة غير صحيحة";
            return RedirectToAction(nameof(Settings));
        }

        var success = await settingsService.UpdateServiceFeeAsync(model);
        if (success)
        {
            TempData["SuccessMessage"] = localizer["Msg_ServiceFeeUpdated"].Value;
        }
        else
        {
            TempData["ErrorMessage"] = "تعذر تحديث الخدمة";
        }

        return RedirectToAction(nameof(Settings));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateService(CreateServiceInputViewModel model)
    {
        if (createServiceValidator != null)
        {
            var result = createServiceValidator.Validate(model);
            if (!result.IsValid)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
        }

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage ?? "يرجى إدخال كافة بيانات الخدمة الجديدة بشكل صحيح";
            return RedirectToAction(nameof(Settings));
        }

        var success = await settingsService.CreateServiceAsync(model);
        if (success)
        {
            TempData["SuccessMessage"] = localizer["Msg_ServiceCreated"].Value;
        }
        else
        {
            TempData["ErrorMessage"] = "الخدمة موجودة بالفعل أو الاسم مكرر";
        }

        return RedirectToAction(nameof(Settings));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateCommission(UpdateCommissionInputViewModel model)
    {
        if (updateCommissionValidator != null)
        {
            var result = updateCommissionValidator.Validate(model);
            if (!result.IsValid)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
        }

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage ?? "يرجى إدخال نسبة عمولة صحيحة بين 0% و 100%";
            return RedirectToAction(nameof(Settings));
        }

        var success = await settingsService.UpdateCommissionRateAsync(model, DefaultAdminId);
        if (success)
        {
            TempData["SuccessMessage"] = localizer["Msg_CommissionUpdated"].Value;
        }
        else
        {
            TempData["ErrorMessage"] = "تعذر تحديث نسبة العمولة";
        }

        return RedirectToAction(nameof(Settings));
    }
}

