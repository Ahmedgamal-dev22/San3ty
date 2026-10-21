using Microsoft.AspNetCore.Mvc;
using San3ty.Application.Interfaces;
using San3ty.Application.ViewModels.Technician;
using San3ty.Domain.Enums;

namespace San3ty.Web.Controllers;

public class TechnicianController(ITechnicianService technicianService) : Controller
{
    private const string TechCookieName = "San3ty_CurrentTechId";

    private async Task<int> GetCurrentTechnicianIdAsync()
    {
        if (Request.Cookies.TryGetValue(TechCookieName, out var cookieVal) && int.TryParse(cookieVal, out var id))
        {
            return id;
        }
        var all = await technicianService.GetAllMockTechniciansAsync();
        return all.FirstOrDefault()?.Id ?? 1;
    }

    private async Task PopulateViewBagsAsync(int currentTechId)
    {
        ViewBag.AllTechnicians = await technicianService.GetAllMockTechniciansAsync();
        ViewBag.CurrentTechId = currentTechId;
    }

    public async Task<IActionResult> SwitchTechnician(int id)
    {
        Response.Cookies.Append(TechCookieName, id.ToString(), new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddDays(7),
            IsEssential = true
        });
        TempData["SuccessMessage"] = "تم التبديل بنجاح إلى ملف الفني المختار.";
        return RedirectToAction(nameof(Dashboard));
    }

    [HttpGet]
    public async Task<IActionResult> RegisterTechnician()
    {
        var techId = await GetCurrentTechnicianIdAsync();
        await PopulateViewBagsAsync(techId);
        ViewBag.ServicesList = await technicianService.GetAllServicesAsync();
        return View(new CreateTechnicianVm());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterTechnician(CreateTechnicianVm model)
    {
        var currentTechId = await GetCurrentTechnicianIdAsync();
        if (!ModelState.IsValid)
        {
            await PopulateViewBagsAsync(currentTechId);
            ViewBag.ServicesList = await technicianService.GetAllServicesAsync();
            return View(model);
        }

        var newTechId = await technicianService.CreateTechnicianAsync(model);
        if (newTechId > 0)
        {
            Response.Cookies.Append(TechCookieName, newTechId.ToString(), new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddDays(7),
                IsEssential = true
            });
            TempData["SuccessMessage"] = $"تم تسجيل الفني '{model.FullName}' بنجاح وحفظه في قاعدة البيانات والتبديل إليه!";
            return RedirectToAction(nameof(Dashboard));
        }

        TempData["ErrorMessage"] = "تعذر تسجيل الفني، تأكد من التخصص.";
        await PopulateViewBagsAsync(currentTechId);
        ViewBag.ServicesList = await technicianService.GetAllServicesAsync();
        return View(model);
    }

    public async Task<IActionResult> Dashboard()
    {
        var techId = await GetCurrentTechnicianIdAsync();
        await PopulateViewBagsAsync(techId);
        var vm = await technicianService.GetDashboardAsync(techId);
        return View(vm);
    }

    public async Task<IActionResult> IncomingBookings()
    {
        var techId = await GetCurrentTechnicianIdAsync();
        await PopulateViewBagsAsync(techId);
        var list = await technicianService.GetIncomingBookingsAsync(techId);
        return View(list);
    }

    public async Task<IActionResult> BookingHistory(BookingStatus? status)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        await PopulateViewBagsAsync(techId);
        ViewBag.CurrentFilter = status;
        var list = await technicianService.GetBookingHistoryAsync(techId, status);
        return View(list);
    }

    public async Task<IActionResult> BookingDetails(int id)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        await PopulateViewBagsAsync(techId);
        var details = await technicianService.GetBookingDetailsAsync(id, techId);
        if (details == null) return NotFound();
        return View(details);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AcceptBooking(int id)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        var success = await technicianService.AcceptBookingAsync(id, techId);
        if (success)
            TempData["SuccessMessage"] = "تم قبول طلب الحجز بنجاح! سيتم إشعار العميل والتواصل لتأكيد الموعد النهائي.";
        else
            TempData["ErrorMessage"] = "تعذر قبول الطلب، ربما تغيرت حالته بالفعل.";

        return RedirectToAction(nameof(BookingDetails), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectBooking(int id, string reason)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        var success = await technicianService.RejectBookingAsync(id, techId, reason);
        if (success)
            TempData["SuccessMessage"] = "تم رفض طلب الحجز وإشعار العميل بالسبب.";
        else
            TempData["ErrorMessage"] = "تعذر رفض الطلب.";

        return RedirectToAction(nameof(IncomingBookings));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ProposeReschedule(int id, DateTime newDate, TimeSlot newSlot)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        var success = await technicianService.ProposeRescheduleAsync(id, techId, newDate, newSlot);
        if (success)
            TempData["SuccessMessage"] = "تم إرسال اقتراح الموعد البديل للعميل بنجاح.";
        else
            TempData["ErrorMessage"] = "تعذر إرسال الموعد البديل.";

        return RedirectToAction(nameof(BookingDetails), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StartService(int id)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        var success = await technicianService.StartServiceAsync(id, techId);
        if (success)
            TempData["SuccessMessage"] = "تم بدء التنفيذ الميداني للخدمة وتحويل الحالة إلى (قيد التنفيذ / In Progress).";
        else
            TempData["ErrorMessage"] = "تعذر بدء التنفيذ.";

        return RedirectToAction(nameof(BookingDetails), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> RequestExtraCost(int id)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        await PopulateViewBagsAsync(techId);
        var model = await technicianService.GetExtraCostRequestFormAsync(id, techId);
        if (model == null) return NotFound();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestExtraCost(RequestExtraCostVm model)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        if (!ModelState.IsValid)
        {
            await PopulateViewBagsAsync(techId);
            return View(model);
        }

        var success = await technicianService.RequestExtraCostAsync(model, techId);
        if (success)
        {
            TempData["SuccessMessage"] = "تم إرسال طلب التكلفة الإضافية للعميل بنجاح. لا تبدأ العمل الإضافي إلا بعد موافقة العميل وسداده الفوري.";
            return RedirectToAction(nameof(BookingDetails), new { id = model.BookingId });
        }

        TempData["ErrorMessage"] = "حدث خطأ أثناء إرسال طلب التكلفة الإضافية.";
        await PopulateViewBagsAsync(techId);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> IssueInvoice(int id)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        await PopulateViewBagsAsync(techId);
        var model = await technicianService.GetIssueInvoiceFormAsync(id, techId);
        if (model == null) return NotFound();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IssueInvoice(IssueInvoiceVm model)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        if (!ModelState.IsValid)
        {
            await PopulateViewBagsAsync(techId);
            return View(model);
        }

        var success = await technicianService.IssueInvoiceAsync(model, techId);
        if (success)
        {
            TempData["SuccessMessage"] = "تم إصدار الفاتورة وتوثيق البنود بنجاح. تم إشعار العميل بسداد المبلغ المتبقي، وستتحول الخدمة لمكتملة فور نجاح سداده.";
            return RedirectToAction(nameof(BookingDetails), new { id = model.BookingId });
        }

        TempData["ErrorMessage"] = "تعذر إصدار الفاتورة، تأكد من صحة البيانات.";
        await PopulateViewBagsAsync(techId);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> CancelBooking(int id)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        await PopulateViewBagsAsync(techId);
        var model = await technicianService.GetCancelBookingFormAsync(id, techId);
        if (model == null) return NotFound();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelBooking(CancelBookingVm model)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        if (!ModelState.IsValid)
        {
            await PopulateViewBagsAsync(techId);
            return View(model);
        }

        var success = await technicianService.CancelBookingAsync(model, techId);
        if (success)
        {
            if (model.IsLateCancellation)
                TempData["WarningMessage"] = "تم إلغاء الحجز. نظراً لأن الإلغاء تم قبل الموعد بأقل من 24 ساعة، تم تسجيل مخالفة إلغاء متأخر على حسابك وفقاً للائحة.";
            else
                TempData["SuccessMessage"] = "تم إلغاء الحجز بنجاح ودون تسجيل مخالفة.";

            return RedirectToAction(nameof(BookingHistory));
        }

        TempData["ErrorMessage"] = "تعذر إلغاء الحجز.";
        await PopulateViewBagsAsync(techId);
        return View(model);
    }

    public async Task<IActionResult> Calendar()
    {
        var techId = await GetCurrentTechnicianIdAsync();
        await PopulateViewBagsAsync(techId);
        var vm = await technicianService.GetCalendarAsync(techId);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddSlot(AddSlotInputVm newSlot)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        if (!ModelState.IsValid)
        {
            await PopulateViewBagsAsync(techId);
            var vm = await technicianService.GetCalendarAsync(techId);
            vm.NewSlot = newSlot;
            return View(nameof(Calendar), vm);
        }

        await technicianService.AddSlotAsync(techId, newSlot);
        TempData["SuccessMessage"] = "تم إضافة الفترة الزمنية إلى جدول مواعيدك بنجاح.";
        return RedirectToAction(nameof(Calendar));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSlot(int slotId)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        await technicianService.DeleteSlotAsync(slotId, techId);
        TempData["SuccessMessage"] = "تم إزالة الفترة من جدول مواعيدك.";
        return RedirectToAction(nameof(Calendar));
    }

    public async Task<IActionResult> Wallet()
    {
        var techId = await GetCurrentTechnicianIdAsync();
        await PopulateViewBagsAsync(techId);
        var vm = await technicianService.GetWalletAsync(techId);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestWithdrawal(decimal newWithdrawalAmount)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        var success = await technicianService.RequestWithdrawalAsync(techId, newWithdrawalAmount);
        if (success)
            TempData["SuccessMessage"] = $"تم إرسال طلب سحب مبلغ {newWithdrawalAmount:N0} ج.م بنجاح، وهو قيد مراجعة الإدارة.";
        else
            TempData["ErrorMessage"] = "فشل طلب السحب: تأكد أن رصيدك كافٍ وأن المبلغ لا يقل عن 100 ج.م.";

        return RedirectToAction(nameof(Wallet));
    }

    public async Task<IActionResult> Reviews()
    {
        var techId = await GetCurrentTechnicianIdAsync();
        await PopulateViewBagsAsync(techId);
        var vm = await technicianService.GetReviewsAsync(techId);
        return View(vm);
    }

    public async Task<IActionResult> Profile()
    {
        var techId = await GetCurrentTechnicianIdAsync();
        await PopulateViewBagsAsync(techId);
        var vm = await technicianService.GetProfileAsync(techId);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfile(TechnicianProfileVm model)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        if (!ModelState.IsValid)
        {
            await PopulateViewBagsAsync(techId);
            var current = await technicianService.GetProfileAsync(techId);
            model.ServiceAreas = current.ServiceAreas;
            model.ServiceName = current.ServiceName;
            model.InspectionFee = current.InspectionFee;
            return View(nameof(Profile), model);
        }

        var success = await technicianService.UpdateProfileAsync(model, techId);
        if (success)
            TempData["SuccessMessage"] = "تم تحديث بيانات الملف المهني بنجاح.";
        else
            TempData["ErrorMessage"] = "تعذر تحديث البيانات.";

        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddServiceArea(string governorate, string district)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        var success = await technicianService.AddServiceAreaAsync(techId, governorate, district);
        if (success)
            TempData["SuccessMessage"] = "تمت إضافة منطقة التغطية بنجاح.";
        else
            TempData["ErrorMessage"] = "المنطقة مضافة مسبقاً أو البيانات غير مكتملة.";

        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteServiceArea(int areaId)
    {
        var techId = await GetCurrentTechnicianIdAsync();
        await technicianService.DeleteServiceAreaAsync(areaId, techId);
        TempData["SuccessMessage"] = "تم حذف منطقة التغطية.";
        return RedirectToAction(nameof(Profile));
    }

    public async Task<IActionResult> AccountStatus()
    {
        var techId = await GetCurrentTechnicianIdAsync();
        await PopulateViewBagsAsync(techId);
        var vm = await technicianService.GetAccountStatusAsync(techId);
        return View(vm);
    }
}
