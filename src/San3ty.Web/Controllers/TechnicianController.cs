using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using San3ty.Application.Interfaces;
using San3ty.Application.Interfaces.Technicians;
using San3ty.Application.ViewModels.Technician;
using San3ty.Domain.Enums;
using San3ty.Web.Resources;

namespace San3ty.Web.Controllers;

public class TechnicianController(
    ITechnicianDashboardService dashboardService,
    IBookingService bookingService,
    IBookingCostService bookingCostService,
    ICalendarService calendarService,
    IWalletService walletService,
    IReviewService reviewService,
    ITechnicianProfileService profileService,
    ITechnicianRegistrationService registrationService,
    ITechnicianMockService mockService,
    IStringLocalizer<SharedResource> localizer,
    IValidator<CreateTechnicianViewModel>? createTechnicianValidator = null,
    IValidator<IssueInvoiceViewModel>? issueInvoiceValidator = null,
    IValidator<RequestExtraCostViewModel>? requestExtraCostValidator = null,
    IValidator<CancelBookingViewModel>? cancelBookingValidator = null,
    IValidator<AddSlotInputViewModel>? addSlotValidator = null,
    IValidator<TechnicianProfileViewModel>? profileValidator = null) : Controller
{
    private const string TechCookieName = "San3ty_CurrentTechId";

    private async Task<int> GetCurrentTechnicianIdAsync()
    {
        if (Request.Cookies.TryGetValue(TechCookieName, out var cookieVal) && int.TryParse(cookieVal, out var id))
        {
            return id;
        }
        var all = await mockService.GetAllMockTechniciansAsync();
        return all.FirstOrDefault()?.Id ?? 1;
    }

    private async Task PopulateViewBagsAsync(int currentTechId)
    {
        ViewBag.AllTechnicians = await mockService.GetAllMockTechniciansAsync();
        ViewBag.CurrentTechId = currentTechId;
    }

    public async Task<IActionResult> SwitchTechnician(int id)
    {
        Response.Cookies.Append(TechCookieName, id.ToString(), new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddDays(7),
            IsEssential = true
        });
        TempData["SuccessMessage"] = localizer["Msg_SwitchSuccess"].Value;
        return RedirectToAction(nameof(Dashboard));
    }

    [HttpGet]
    public async Task<IActionResult> RegisterTechnician()
    {
        var techId = await GetCurrentTechnicianIdAsync();
        await PopulateViewBagsAsync(techId);
        ViewBag.ServicesList = await registrationService.GetAllServicesAsync();
        return View(new CreateTechnicianViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterTechnician(CreateTechnicianViewModel model)
    {
        if (createTechnicianValidator != null)
        {
            var result = createTechnicianValidator.Validate(model);
            if (!result.IsValid)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
        }

        var currentTechId = await GetCurrentTechnicianIdAsync();
        if (!ModelState.IsValid)
        {
            await PopulateViewBagsAsync(currentTechId);
            ViewBag.ServicesList = await registrationService.GetAllServicesAsync();
            return View(model);
        }

        var newTechId = await registrationService.CreateTechnicianAsync(model);
        if (newTechId > 0)
        {
            Response.Cookies.Append(TechCookieName, newTechId.ToString(), new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddDays(7),
                IsEssential = true
            });
            TempData["SuccessMessage"] = string.Format(localizer["Msg_TechRegistered"].Value, model.FullName);
            return RedirectToAction(nameof(Dashboard));
        }

        TempData["ErrorMessage"] = localizer["Msg_TechRegisterFailed"].Value;
        await PopulateViewBagsAsync(currentTechId);
        ViewBag.ServicesList = await registrationService.GetAllServicesAsync();
        return View(model);
    }

    public async Task<IActionResult> Dashboard()
    {
        var techId = await GetCurrentTechnicianIdAsync();
        await PopulateViewBagsAsync(techId);
        var vm = await dashboardService.GetDashboardAsync(techId);
        return View(vm);
    }

    public async Task<IActionResult> IncomingBookings()
    {
        var techId = await GetCurrentTechnicianIdAsync();
        await PopulateViewBagsAsync(techId);
        var list = await bookingService.GetIncomingBookingsAsync(techId);
        return View(list);
    }

    public async Task<IActionResult> BookingHistory(BookingStatus? status)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        await PopulateViewBagsAsync(techId);
        ViewBag.CurrentFilter = status;
        var list = await bookingService.GetBookingHistoryAsync(techId, status);
        return View(list);
    }

    public async Task<IActionResult> BookingDetails(int id)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        await PopulateViewBagsAsync(techId);
        var details = await bookingService.GetBookingDetailsAsync(id, techId);
        if (details == null) return NotFound();
        return View(details);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AcceptBooking(int id)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        var success = await bookingService.AcceptBookingAsync(id, techId);
        if (success)
            TempData["SuccessMessage"] = localizer["Msg_BookingAccepted"].Value;
        else
            TempData["ErrorMessage"] = localizer["Msg_BookingAcceptFailed"].Value;

        return RedirectToAction(nameof(BookingDetails), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectBooking(int id, string reason)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        var success = await bookingService.RejectBookingAsync(id, techId, reason);
        if (success)
            TempData["SuccessMessage"] = localizer["Msg_BookingRejected"].Value;
        else
            TempData["ErrorMessage"] = localizer["Msg_BookingRejectFailed"].Value;

        return RedirectToAction(nameof(IncomingBookings));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ProposeReschedule(int id, DateTime newDate, TimeSlot newSlot)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        var success = await bookingService.ProposeRescheduleAsync(id, techId, newDate, newSlot);
        if (success)
            TempData["SuccessMessage"] = localizer["Msg_RescheduleSent"].Value;
        else
            TempData["ErrorMessage"] = localizer["Msg_RescheduleFailed"].Value;

        return RedirectToAction(nameof(BookingDetails), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StartService(int id)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        var success = await bookingService.StartServiceAsync(id, techId);
        if (success)
            TempData["SuccessMessage"] = localizer["Msg_ServiceStarted"].Value;
        else
            TempData["ErrorMessage"] = localizer["Msg_ServiceStartFailed"].Value;

        return RedirectToAction(nameof(BookingDetails), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> RequestExtraCost(int id)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        await PopulateViewBagsAsync(techId);
        var model = await bookingCostService.GetExtraCostRequestFormAsync(id, techId);
        if (model == null) return NotFound();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestExtraCost(RequestExtraCostViewModel model)
    {
        if (requestExtraCostValidator != null)
        {
            var result = requestExtraCostValidator.Validate(model);
            if (!result.IsValid)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
        }

        var techId = await GetCurrentTechnicianIdAsync();
        if (!ModelState.IsValid)
        {
            await PopulateViewBagsAsync(techId);
            return View(model);
        }

        var success = await bookingCostService.RequestExtraCostAsync(model, techId);
        if (success)
        {
            TempData["SuccessMessage"] = localizer["Msg_ExtraCostSent"].Value;
            return RedirectToAction(nameof(BookingDetails), new { id = model.BookingId });
        }

        TempData["ErrorMessage"] = localizer["Msg_ExtraCostFailed"].Value;
        await PopulateViewBagsAsync(techId);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> IssueInvoice(int id)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        await PopulateViewBagsAsync(techId);
        var model = await bookingCostService.GetIssueInvoiceFormAsync(id, techId);
        if (model == null) return NotFound();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IssueInvoice(IssueInvoiceViewModel model)
    {
        if (issueInvoiceValidator != null)
        {
            var result = issueInvoiceValidator.Validate(model);
            if (!result.IsValid)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
        }

        var techId = await GetCurrentTechnicianIdAsync();
        if (!ModelState.IsValid)
        {
            await PopulateViewBagsAsync(techId);
            return View(model);
        }

        var success = await bookingCostService.IssueInvoiceAsync(model, techId);
        if (success)
        {
            TempData["SuccessMessage"] = localizer["Msg_InvoiceIssued"].Value;
            return RedirectToAction(nameof(BookingDetails), new { id = model.BookingId });
        }

        TempData["ErrorMessage"] = localizer["Msg_InvoiceFailed"].Value;
        await PopulateViewBagsAsync(techId);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> CancelBooking(int id)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        await PopulateViewBagsAsync(techId);
        var model = await bookingCostService.GetCancelBookingFormAsync(id, techId);
        if (model == null) return NotFound();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelBooking(CancelBookingViewModel model)
    {
        if (cancelBookingValidator != null)
        {
            var result = cancelBookingValidator.Validate(model);
            if (!result.IsValid)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
        }

        var techId = await GetCurrentTechnicianIdAsync();
        if (!ModelState.IsValid)
        {
            await PopulateViewBagsAsync(techId);
            return View(model);
        }

        var success = await bookingCostService.CancelBookingAsync(model, techId);
        if (success)
        {
            if (model.IsLateCancellation)
                TempData["WarningMessage"] = localizer["Msg_CancelLateViolation"].Value;
            else
                TempData["SuccessMessage"] = localizer["Msg_CancelClean"].Value;

            return RedirectToAction(nameof(BookingHistory));
        }

        TempData["ErrorMessage"] = localizer["Msg_CancelFailed"].Value;
        await PopulateViewBagsAsync(techId);
        return View(model);
    }

    public async Task<IActionResult> Calendar()
    {
        var techId = await GetCurrentTechnicianIdAsync();
        await PopulateViewBagsAsync(techId);
        var vm = await calendarService.GetCalendarAsync(techId);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddSlot(AddSlotInputViewModel newSlot)
    {
        if (addSlotValidator != null)
        {
            var result = addSlotValidator.Validate(newSlot);
            if (!result.IsValid)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
        }

        var techId = await GetCurrentTechnicianIdAsync();
        if (!ModelState.IsValid)
        {
            await PopulateViewBagsAsync(techId);
            var vm = await calendarService.GetCalendarAsync(techId);
            vm.NewSlot = newSlot;
            return View(nameof(Calendar), vm);
        }

        await calendarService.AddSlotAsync(techId, newSlot);
        TempData["SuccessMessage"] = localizer["Msg_SlotAdded"].Value;
        return RedirectToAction(nameof(Calendar));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSlot(int slotId)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        await calendarService.DeleteSlotAsync(slotId, techId);
        TempData["SuccessMessage"] = localizer["Msg_SlotDeleted"].Value;
        return RedirectToAction(nameof(Calendar));
    }

    public async Task<IActionResult> Wallet()
    {
        var techId = await GetCurrentTechnicianIdAsync();
        await PopulateViewBagsAsync(techId);
        var vm = await walletService.GetWalletAsync(techId);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestWithdrawal(decimal newWithdrawalAmount)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        var success = await walletService.RequestWithdrawalAsync(techId, newWithdrawalAmount);
        if (success)
            TempData["SuccessMessage"] = string.Format(localizer["Msg_WithdrawalSuccess"].Value, newWithdrawalAmount.ToString("N0"));
        else
            TempData["ErrorMessage"] = localizer["Msg_WithdrawalFailed"].Value;

        return RedirectToAction(nameof(Wallet));
    }

    public async Task<IActionResult> Reviews()
    {
        var techId = await GetCurrentTechnicianIdAsync();
        await PopulateViewBagsAsync(techId);
        var vm = await reviewService.GetReviewsAsync(techId);
        return View(vm);
    }

    public async Task<IActionResult> Profile()
    {
        var techId = await GetCurrentTechnicianIdAsync();
        await PopulateViewBagsAsync(techId);
        var vm = await profileService.GetProfileAsync(techId);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfile(TechnicianProfileViewModel model)
    {
        if (profileValidator != null)
        {
            var result = profileValidator.Validate(model);
            if (!result.IsValid)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
        }

        var techId = await GetCurrentTechnicianIdAsync();
        if (!ModelState.IsValid)
        {
            await PopulateViewBagsAsync(techId);
            var current = await profileService.GetProfileAsync(techId);
            model.ServiceAreas = current.ServiceAreas;
            model.ServiceName = current.ServiceName;
            model.InspectionFee = current.InspectionFee;
            return View(nameof(Profile), model);
        }

        var success = await profileService.UpdateProfileAsync(model, techId);
        if (success)
            TempData["SuccessMessage"] = localizer["Msg_ProfileUpdated"].Value;
        else
            TempData["ErrorMessage"] = localizer["Msg_ProfileUpdateFailed"].Value;

        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddServiceArea(string governorate, string district)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        var success = await profileService.AddServiceAreaAsync(techId, governorate, district);
        if (success)
            TempData["SuccessMessage"] = localizer["Msg_AreaAdded"].Value;
        else
            TempData["ErrorMessage"] = localizer["Msg_AreaAddFailed"].Value;

        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteServiceArea(int areaId)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        await profileService.DeleteServiceAreaAsync(areaId, techId);
        TempData["SuccessMessage"] = localizer["Msg_AreaDeleted"].Value;
        return RedirectToAction(nameof(Profile));
    }

    public async Task<IActionResult> AccountStatus()
    {
        var techId = await GetCurrentTechnicianIdAsync();
        await PopulateViewBagsAsync(techId);
        var vm = await dashboardService.GetAccountStatusAsync(techId);
        return View(vm);
    }
}