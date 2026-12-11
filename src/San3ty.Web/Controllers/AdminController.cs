using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using San3ty.Application.Interfaces.Admin;
using San3ty.Application.ViewModels.Admin;
using San3ty.Domain.Entities.Models;
using San3ty.Domain.Enums;
using San3ty.Infrastructure.Data;
using San3ty.Web.Resources;

namespace San3ty.Web.Controllers;

/// <summary>
/// Controller for the Central Administration Portal.
/// Protected by Role-based Authorization: Only Administrators can access these endpoints.
/// </summary>
// كنترولر لوحة تحكم إدارة المنصة: اعتماد الفنيين، فض الشكاوى، طلبات سحب الأرباح، وإعدادات الخدمات والعمولة
[Authorize(Roles = IdentitySeeder.RoleAdmin)]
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
    IValidator<UpdateCommissionInputViewModel>? updateCommissionValidator = null,
    UserManager<ApplicationUser>? userManager = null,
    AppDbContext? dbContext = null,
    IAdminOperationsService? operationsService = null) : Controller
{
    private async Task<int> GetCurrentAdminIdAsync()
    {
        if (dbContext == null)
        {
            return 1;
        }

        if (User.Identity?.IsAuthenticated == true && userManager != null)
        {
            var identityUser = await userManager.GetUserAsync(User);
            if (identityUser != null && !string.IsNullOrWhiteSpace(identityUser.Email))
            {
                var admin = await dbContext.Admins
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a => a.Email == identityUser.Email);

                if (admin != null)
                {
                    return admin.Id;
                }

                // Create domain admin profile linked to this authenticated Identity admin if missing
                var newAdmin = new Admin
                {
                    FullName = identityUser.FullName,
                    Email = identityUser.Email,
                    PhoneNumber = identityUser.PhoneNumber ?? $"010{Random.Shared.Next(10000000, 99999999)}",
                    AccountStatus = AccountStatus.Active,
                    IsEmailVerified = identityUser.EmailConfirmed,
                    CreatedAt = DateTime.UtcNow
                };
                dbContext.Admins.Add(newAdmin);
                await dbContext.SaveChangesAsync();
                return newAdmin.Id;
            }
        }

        return await dbContext.Admins.Select(a => a.Id).FirstOrDefaultAsync();
    }

    // =========================================================================
    // 1. Dashboard
    // =========================================================================
    // صفحة لوحة تحكم الإدارة ومؤشرات الأداء العامة (KPIs)
    [HttpGet]
    public async Task<IActionResult> Dashboard()
    {
        var vm = await dashboardService.GetDashboardDataAsync();
        return View(vm);
    }

    // =========================================================================
    // 2. Technician Verification
    // =========================================================================
    // صفحة فحص ومراجعة واعتماد أوراق الفنيين الجدد
    [HttpGet]
    public async Task<IActionResult> Technicians(
        VerificationStatus? status,
        string? searchTerm,
        string? sortBy,
        bool isAscending = false,
        int page = 1)
    {
        if (page < 1) page = 1;
        var vm = await technicianService.GetTechniciansListAsync(status, searchTerm, sortBy, isAscending, pageNumber: page, pageSize: 10);
        return View(vm);
    }

    // صفحة مراجعة المستندات والفيش الجنائي والبطاقة لفني محدد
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

    // زرار اعتماد أو رفض الفني مع تسجيل قرار الإدارة والسبب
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

        var adminId = await GetCurrentAdminIdAsync();
        var success = await technicianService.VerifyTechnicianAsync(model, adminId);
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

    // مراجعة مستند فردي للفني (اعتماد أو طلب إعادة رفع مع ملاحظة)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewDocument(ReviewTechnicianDocumentInputViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "بيانات مراجعة المستند غير مكتملة.";
            return RedirectToAction(nameof(TechnicianDetails), new { id = model.TechnicianId });
        }

        var adminId = await GetCurrentAdminIdAsync();
        var success = await technicianService.ReviewDocumentAsync(model, adminId);
        if (success)
        {
            TempData["SuccessMessage"] = model.ReviewStatus == DocReviewStatus.Accepted
                ? "تم قبول المستند وتحديث حالة المراجعة."
                : "تم طلب إعادة رفع المستند وتوجيه إشعار المراجعة.";
        }
        else
        {
            TempData["ErrorMessage"] = "تعذر تحديث حالة المستند المطلوب.";
        }

        return RedirectToAction(nameof(TechnicianDetails), new { id = model.TechnicianId });
    }

    // =========================================================================
    // 3. Complaints & Disputes Management
    // =========================================================================
    // صفحة إدارة وفض الشكاوى والنزاعات بين العملاء والفنيين
    [HttpGet]
    public async Task<IActionResult> Complaints(ComplaintStatus? status)
    {
        var vm = await complaintService.GetComplaintsListAsync(status);
        return View(vm);
    }

    // زرار حل الشكوى وتحديد نوع التعويض (زيارة مجانية / استرداد / فحص)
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

        var adminId = await GetCurrentAdminIdAsync();
        var success = await complaintService.ResolveComplaintAsync(model, adminId);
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
    // صفحة مراجعة طلبات سحب الأرباح والتحويلات المالية للفنيين
    [HttpGet]
    public async Task<IActionResult> Withdrawals(WithdrawalStatus? status)
    {
        var vm = await financialService.GetWithdrawalsListAsync(status);
        return View(vm);
    }

    // زرار الموافقة على تحويل الأرباح أو رفض الطلب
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

        var adminId = await GetCurrentAdminIdAsync();
        var success = await financialService.ReviewWithdrawalAsync(model, adminId);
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
    // صفحة إدارة حسابات المستخدمين والتحكم في حالات الحسابات
    [HttpGet]
    public async Task<IActionResult> Users(string? search, string? role, AccountStatus? status, string? sortBy = "date", bool isAscending = false)
    {
        var vm = await userService.GetUsersListAsync(search, role, status, sortBy, isAscending);
        return View(vm);
    }

    // زرار تجميد أو إعادة تفعيل حساب مستخدم (عميل أو فني)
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

        var adminId = await GetCurrentAdminIdAsync();
        var success = await userService.ChangeUserStatusAsync(model, adminId);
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
    // صفحة إعدادات المنصة وإدارة تصنيفات الخدمات ونسبة العمولة
    [HttpGet]
    public async Task<IActionResult> Settings()
    {
        var vm = await settingsService.GetPlatformSettingsAsync();
        return View(vm);
    }

    // زرار تعديل رسم المعاينة الأساسي لخدمة معينة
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

    // زرار إضافة تخصص وخدمة صيانة جديدة في المنصة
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

    // زرار تحديث نسبة عمولة المنصة العامة (Commission Rate)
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

        var adminId = await GetCurrentAdminIdAsync();
        var success = await settingsService.UpdateCommissionRateAsync(model, adminId);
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

    // =========================================================================
    // 7. Full Platform Operations: Bookings, Reviews, Warranty Claims, Transactions
    // =========================================================================

    [HttpGet]
    public async Task<IActionResult> Bookings(BookingStatus? status = null, string? search = null, int page = 1)
    {
        if (operationsService == null) return NotFound();
        var vm = await operationsService.GetBookingsListAsync(status, search, pageNumber: page, pageSize: 15);
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> BookingDetails(int id)
    {
        if (operationsService == null) return NotFound();
        var vm = await operationsService.GetBookingDetailsAsync(id);
        if (vm == null)
        {
            TempData["ErrorMessage"] = "لم يتم العثور على طلب الحجز المطلوب.";
            return RedirectToAction(nameof(Bookings));
        }
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelBooking(AdminCancelBookingInputViewModel model)
    {
        if (operationsService == null) return NotFound();
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage ?? "يرجى كتابة سبب الإلغاء الإداري بوضوح.";
            return RedirectToAction(nameof(BookingDetails), new { id = model.BookingId });
        }

        var adminId = await GetCurrentAdminIdAsync();
        var success = await operationsService.AdminCancelBookingAsync(model, adminId);
        if (success)
            TempData["SuccessMessage"] = "تم إلغاء الحجز إدارياً ومعالجة استرداد العربون (إن وجد) بنجاح.";
        else
            TempData["ErrorMessage"] = "تعذر إلغاء الحجز (قد يكون مكتمل أو ملغي بالفعل).";

        return RedirectToAction(nameof(BookingDetails), new { id = model.BookingId });
    }

    [HttpGet]
    public async Task<IActionResult> Reviews(bool? isHidden = null, string? search = null)
    {
        if (operationsService == null) return NotFound();
        var vm = await operationsService.GetReviewsListAsync(isHidden, search);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleReviewVisibility(int reviewId, bool? currentHiddenFilter = null, string? currentSearch = null)
    {
        if (operationsService == null) return NotFound();
        var adminId = await GetCurrentAdminIdAsync();
        var success = await operationsService.ToggleReviewVisibilityAsync(reviewId, adminId);
        if (success)
            TempData["SuccessMessage"] = "تم تحديث حالة ظهور التقييم وإعادة احتساب متوسط تقييم الفني بنجاح.";
        else
            TempData["ErrorMessage"] = "لم يتم العثور على التقييم المطلوب.";

        return RedirectToAction(nameof(Reviews), new { isHidden = currentHiddenFilter, search = currentSearch });
    }

    [HttpGet]
    public async Task<IActionResult> WarrantyClaims(WarrantyStatus? status = null)
    {
        if (operationsService == null) return NotFound();
        var vm = await operationsService.GetWarrantyClaimsListAsync(status);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateWarrantyStatus(UpdateWarrantyStatusInputViewModel model)
    {
        if (operationsService == null) return NotFound();
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "بيانات تحديث طلب الضمان غير صالحة.";
            return RedirectToAction(nameof(WarrantyClaims));
        }

        var adminId = await GetCurrentAdminIdAsync();
        var success = await operationsService.UpdateWarrantyStatusAsync(model, adminId);
        if (success)
            TempData["SuccessMessage"] = "تم تحديث حالة طلب الضمان بنجاح.";
        else
            TempData["ErrorMessage"] = "تعذر العثور على طلب الضمان المطلوب.";

        return RedirectToAction(nameof(WarrantyClaims));
    }

    [HttpGet]
    public async Task<IActionResult> Transactions(TransactionType? type = null, string? search = null)
    {
        if (operationsService == null) return NotFound();
        var vm = await operationsService.GetTransactionsListAsync(type, search);
        return View(vm);
    }
}

