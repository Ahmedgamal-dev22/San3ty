using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using San3ty.Application.Interfaces.Customer;
using San3ty.Application.ViewModels.Customer;
using San3ty.Domain.Entities.Models;
using San3ty.Domain.Enums;
using San3ty.Infrastructure.Data;
using San3ty.Web.Resources;

namespace San3ty.Web.Controllers;

/// <summary>
/// Controller for the Customer Portal.
/// Handles marketplace discovery, technician booking, deposit checkout, live tracking,
/// invoices, extra costs, warranty claims, ratings, disputes, and AI diagnostics.
/// </summary>
public class CustomerController(
    ICustomerCatalogService catalogService,
    ICustomerBookingService bookingService,
    ICustomerInvoiceService invoiceService,
    ICustomerSupportService supportService,
    ICustomerProfileService profileService,
    ICustomerMockService mockService,
    IStringLocalizer<SharedResource> localizer,
    UserManager<ApplicationUser>? userManager = null,
    IValidator<CreateBookingViewModel>? createBookingValidator = null,
    IValidator<SubmitReviewViewModel>? submitReviewValidator = null,
    IValidator<SubmitWarrantyClaimViewModel>? submitWarrantyClaimValidator = null,
    IValidator<SubmitComplaintViewModel>? submitComplaintValidator = null,
    IValidator<CustomerProfileViewModel>? customerProfileValidator = null,
    IValidator<CustomerAddressViewModel>? customerAddressValidator = null) : Controller
{
    private const string CustomerCookieName = "San3ty_CurrentCustomerId";

    private async Task<int> GetCurrentCustomerIdAsync()
    {
        if (User.Identity?.IsAuthenticated == true && userManager != null)
        {
            var user = await userManager.GetUserAsync(User);
            if (user?.CustomerId.HasValue == true)
            {
                return user.CustomerId.Value;
            }
        }

        if (Request.Cookies.TryGetValue(CustomerCookieName, out var cookieVal) && int.TryParse(cookieVal, out var id))
        {
            return id;
        }
        var all = await mockService.GetAllMockCustomersAsync();
        return all.FirstOrDefault()?.Id ?? 1;
    }

    private async Task PopulateViewBagsAsync(int currentCustomerId)
    {
        ViewBag.AllCustomers = await mockService.GetAllMockCustomersAsync();
        ViewBag.CurrentCustomerId = currentCustomerId;
    }

    public async Task<IActionResult> SwitchCustomer(int id)
    {
        Response.Cookies.Append(CustomerCookieName, id.ToString(), new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddDays(7),
            IsEssential = true
        });
        TempData["SuccessMessage"] = localizer["Msg_SwitchSuccess"].Value;
        return RedirectToAction(nameof(Index));
    }

    // =========================================================================
    // 1. Marketplace & Catalog Discovery
    // =========================================================================
    // صفحة استكشاف الخدمات والكتالوج الرئيسية (Marketplace Catalog)
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        var vm = await catalogService.GetHomeCatalogAsync();
        return View(vm);
    }

    // صفحة البحث المتقدم وفلترة الفنيين (حسب المدينة والتخصص والتقييم)
    [HttpGet]
    public async Task<IActionResult> Search(
        string? specialty,
        string? governorate,
        string? district,
        decimal? maxFee,
        decimal? minRating,
        bool availableTodayOnly = false,
        string? searchQuery = null,
        string? sortBy = null,
        int page = 1)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        var vm = await catalogService.SearchTechniciansAsync(
            specialty, governorate, district, maxFee, minRating, availableTodayOnly, searchQuery, sortBy, pageNumber: page, pageSize: 9);
        return View(vm);
    }

    // صفحة الملف التعريفي للفني وتقييماته وأعماله
    [HttpGet]
    public async Task<IActionResult> TechnicianProfile(int id)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        var vm = await catalogService.GetPublicTechnicianProfileAsync(id);
        if (vm == null)
        {
            TempData["ErrorMessage"] = "الفني المطلوب غير موجود أو غير مفعل حالياً.";
            return RedirectToAction(nameof(Search));
        }

        return View(vm);
    }

    // =========================================================================
    // 2. Booking Flow & Checkout
    // =========================================================================
    // صفحة حجز الميعاد وتحديد وقت الزيارة ووصف العطل
    [HttpGet]
    [Authorize(Roles = IdentitySeeder.RoleClient)]
    public async Task<IActionResult> Book(int technicianId)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        var vm = await bookingService.GetBookingFormAsync(technicianId, customerId);
        if (vm == null)
        {
            TempData["ErrorMessage"] = "بيانات الفني غير متوفرة لإنشاء الحجز.";
            return RedirectToAction(nameof(Search));
        }

        return View(vm);
    }

    // زرار إرسال وتأكيد طلب الحجز الجديد
    [HttpPost]
    [Authorize(Roles = IdentitySeeder.RoleClient)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Book(CreateBookingViewModel input)
    {
        if (createBookingValidator != null)
        {
            var result = createBookingValidator.Validate(input);
            if (!result.IsValid)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
        }

        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        if (!ModelState.IsValid)
        {
            var refreshedVm = await bookingService.GetBookingFormAsync(input.TechnicianId, customerId);
            if (refreshedVm != null)
            {
                input.TechnicianName = refreshedVm.TechnicianName;
                input.ServiceName = refreshedVm.ServiceName;
                input.InspectionDepositAmount = refreshedVm.InspectionDepositAmount;
                input.AvailableSlots = refreshedVm.AvailableSlots;
            }
            return View(input);
        }

        try
        {
            var bookingId = await bookingService.CreateBookingRequestAsync(input, customerId);
            TempData["SuccessMessage"] = "تم تسجيل طلب الحجز بنجاح! يرجى سداد عربون الكشف لتأكيد الحجز فوراً.";
            return RedirectToAction(nameof(Checkout), new { bookingId });
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            var refreshedVm = await bookingService.GetBookingFormAsync(input.TechnicianId, customerId);
            if (refreshedVm != null)
            {
                input.AvailableSlots = refreshedVm.AvailableSlots;
            }
            return View(input);
        }
    }

    // صفحة تأكيد الحجز وسداد عربون الكشف (مع حجز الميعاد مؤقتاً 10 دقائق)
    [HttpGet]
    [Authorize(Roles = IdentitySeeder.RoleClient)]
    public async Task<IActionResult> Checkout(int bookingId)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        var vm = await bookingService.GetCheckoutDetailsAsync(bookingId, customerId);
        if (vm == null)
        {
            TempData["ErrorMessage"] = "غير مصرح لك بالوصول لبيانات هذا الحجز أو تم إلغاؤه.";
            return RedirectToAction("AccessDenied", "Account");
        }

        return View(vm);
    }

    // زرار تأكيد سداد عربون الكشف لبدء تفعيل الحجز
    [HttpPost]
    [Authorize(Roles = IdentitySeeder.RoleClient)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmDepositPayment(int bookingId, string paymentMethod)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        var success = await bookingService.ConfirmBookingDepositPaymentAsync(bookingId, paymentMethod, customerId);

        if (!success)
        {
            TempData["ErrorMessage"] = "فشل تأكيد سداد العربون. يرجى المحاولة مرة أخرى.";
            return RedirectToAction(nameof(Checkout), new { bookingId });
        }

        TempData["SuccessMessage"] = "تم سداد عربون الكشف بنجاح! تم إشعار الفني بطلبك.";
        return RedirectToAction(nameof(BookingDetails), new { id = bookingId });
    }

    // =========================================================================
    // 3. Tracking, Invoicing, Extra Cost
    // =========================================================================
    // صفحة تتبع مسار الحجز خطوة بخطوة بالـ Stepper
    [HttpGet]
    [Authorize(Roles = IdentitySeeder.RoleClient)]
    public async Task<IActionResult> BookingDetails(int id)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        var vm = await bookingService.GetBookingTrackingDetailsAsync(id, customerId);
        if (vm == null)
        {
            TempData["ErrorMessage"] = "غير مصرح لك باستعراض تفاصيل هذا الحجز، هذا الحجز غير تابع لحسابك.";
            return RedirectToAction("AccessDenied", "Account");
        }

        return View(vm);
    }

    // زرار إلغاء الحجز من قِبل العميل واسترداد العربون
    [HttpPost]
    [Authorize(Roles = IdentitySeeder.RoleClient)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelBooking(int bookingId, string reason)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        var success = await bookingService.CancelBookingAsync(bookingId, reason, customerId);

        if (!success)
        {
            TempData["ErrorMessage"] = "تعذر إلغاء الحجز. قد يكون الفني قد وصل بالفعل أو انتهت مهلة الإلغاء المجاني.";
        }
        else
        {
            TempData["SuccessMessage"] = "تم إلغاء الحجز وإعادة عربون الكشف لمحفظتك طبقاً لسياسة الإلغاء (REQ-4.1).";
        }

        return RedirectToAction(nameof(BookingDetails), new { id = bookingId });
    }

    // صفحة مراجعة طلب التكلفة الإضافية المرسل من الفني
    [HttpGet]
    [Authorize(Roles = IdentitySeeder.RoleClient)]
    public async Task<IActionResult> ExtraCost(int bookingId)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        var vm = await invoiceService.GetExtraCostDetailsAsync(bookingId, customerId);
        if (vm == null)
        {
            TempData["ErrorMessage"] = "لا توجد مصاريف إضافية معلقة لهذا الحجز أو غير مصرح لك باستعراضها.";
            return RedirectToAction("AccessDenied", "Account");
        }

        return View(vm);
    }

    // زرار قبول أو رفض طلب التكلفة الإضافية
    [HttpPost]
    [Authorize(Roles = IdentitySeeder.RoleClient)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RespondToExtraCost(int bookingId, bool approve)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        var success = await invoiceService.RespondToExtraCostAsync(bookingId, approve, customerId);

        if (!success)
        {
            TempData["ErrorMessage"] = "حدث خطأ أثناء معالجة ردك على التكلفة الإضافية.";
        }
        else
        {
            TempData["SuccessMessage"] = approve 
                ? "تمت الموافقة على التكلفة الإضافية وسدادها بنجاح! تم إبلاغ الفني لمتابعة العمل."
                : "تم رفض التكلفة الإضافية. سيقتصر العمل على الفحص والتكلفة الأساسية المتفق عليها.";
        }

        return RedirectToAction(nameof(BookingDetails), new { id = bookingId });
    }

    // صفحة الفاتورة الرقمية وتفاصيل سداد المبلغ المتبقي
    [HttpGet]
    [Authorize(Roles = IdentitySeeder.RoleClient)]
    public async Task<IActionResult> Invoice(int bookingId)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        var vm = await invoiceService.GetInvoiceDetailsAsync(bookingId, customerId);
        if (vm == null)
        {
            TempData["ErrorMessage"] = "الفاتورة غير متوفرة لهذا الحجز حالياً أو غير مصرح لك باستعراضها.";
            return RedirectToAction("AccessDenied", "Account");
        }

        return View(vm);
    }

    // زرار سداد الفاتورة بالكامل وتفعيل فترة الضمان
    [HttpPost]
    [Authorize(Roles = IdentitySeeder.RoleClient)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PayInvoice(int bookingId, string paymentMethod)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        var success = await invoiceService.PayInvoiceRemainingBalanceAsync(bookingId, paymentMethod, customerId);

        if (!success)
        {
            TempData["ErrorMessage"] = "فشل سداد متبقي الفاتورة. يرجى المحاولة مرة أخرى.";
            return RedirectToAction(nameof(Invoice), new { bookingId });
        }

        TempData["SuccessMessage"] = "تم سداد الفاتورة بالكامل بنجاح وبدء سريان فترة الضمان لمدة 7 أيام!";
        return RedirectToAction(nameof(BookingDetails), new { id = bookingId });
    }

    // =========================================================================
    // 4. Reviews, Warranties, Complaints
    // =========================================================================
    // صفحة تقييم الفني وكتابة الرأي والملاحظات بعد إنهاء الخدمة
    [HttpGet]
    [Authorize(Roles = IdentitySeeder.RoleClient)]
    public async Task<IActionResult> RateBooking(int bookingId)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        var vm = await supportService.GetReviewFormAsync(bookingId, customerId);
        if (vm == null)
        {
            TempData["ErrorMessage"] = "لا يمكن تقييم هذا الحجز (قد يكون تم تقييمه بالفعل أو غير مكتمل أو غير تابع لحسابك).";
            return RedirectToAction("AccessDenied", "Account");
        }

        return View(vm);
    }

    // زرار إرسال وحفظ تقييم ومراجعة الفني
    [HttpPost]
    [Authorize(Roles = IdentitySeeder.RoleClient)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RateBooking(SubmitReviewViewModel input)
    {
        if (submitReviewValidator != null)
        {
            var result = submitReviewValidator.Validate(input);
            if (!result.IsValid)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
        }

        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var success = await supportService.SubmitReviewAsync(input, customerId);
        if (!success)
        {
            TempData["ErrorMessage"] = "تعذر تسجيل التقييم. قد يكون تم إرسال تقييم مسبق.";
            return RedirectToAction(nameof(BookingDetails), new { id = input.BookingId });
        }

        TempData["SuccessMessage"] = "شكراً لتقييمك! تقييمك يساعد في رفع جودة الخدمات داخل صنعتي.";
        return RedirectToAction(nameof(BookingDetails), new { id = input.BookingId });
    }

    // صفحة تقديم طلب صيانة الضمان المجاني لبند الفاتورة
    [HttpGet]
    [Authorize(Roles = IdentitySeeder.RoleClient)]
    public async Task<IActionResult> WarrantyRequest(int invoiceItemId)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        var vm = await supportService.GetWarrantyClaimFormAsync(invoiceItemId, customerId);
        if (vm == null)
        {
            TempData["ErrorMessage"] = "لا يوجد بند خاضع للضمان أو انتهت فترة الضمان المحددة (7 أيام) أو غير تابع لحسابك.";
            return RedirectToAction("AccessDenied", "Account");
        }

        return View(vm);
    }

    // زرار إرسال وتأكيد طلب الضمان
    [HttpPost]
    [Authorize(Roles = IdentitySeeder.RoleClient)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> WarrantyRequest(SubmitWarrantyClaimViewModel input)
    {
        if (submitWarrantyClaimValidator != null)
        {
            var result = submitWarrantyClaimValidator.Validate(input);
            if (!result.IsValid)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
        }

        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var success = await supportService.SubmitWarrantyClaimAsync(input, customerId);
        if (!success)
        {
            TempData["ErrorMessage"] = "تعذر إرسال طلب الضمان. يرجى التأكد من صلاحية الضمان.";
            return RedirectToAction(nameof(MyBookings));
        }

        TempData["SuccessMessage"] = "تم استلام طلب الضمان بنجاح! سيتم إخطار الفني للمعاينة المجانية طبقاً للضمان.";
        return RedirectToAction(nameof(MyBookings));
    }

    // صفحة تقديم شكوى ونزاع رسمي لإدارة المنصة
    [HttpGet]
    [Authorize(Roles = IdentitySeeder.RoleClient)]
    public async Task<IActionResult> FileComplaint(int bookingId)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        var vm = await supportService.GetComplaintFormAsync(bookingId, customerId);
        if (vm == null)
        {
            TempData["ErrorMessage"] = "غير مصرح لك بتقديم شكوى على هذا الحجز، أو بيانات الحجز غير صالحة.";
            return RedirectToAction("AccessDenied", "Account");
        }

        return View(vm);
    }

    // زرار تصعيد وإرسال الشكوى للأدمن
    [HttpPost]
    [Authorize(Roles = IdentitySeeder.RoleClient)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> FileComplaint(SubmitComplaintViewModel input)
    {
        if (submitComplaintValidator != null)
        {
            var result = submitComplaintValidator.Validate(input);
            if (!result.IsValid)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
        }

        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var success = await supportService.SubmitComplaintAsync(input, customerId);
        if (!success)
        {
            TempData["ErrorMessage"] = "تعذر تسجيل الشكوى أو غير مصرح لك بهذا الإجراء.";
            return RedirectToAction("AccessDenied", "Account");
        }

        TempData["SuccessMessage"] = "تم تصعيد الشكوى لإدارة صنعتي وسيتم مراجعتها واتخاذ الإجراء اللازم فوراً.";
        return RedirectToAction(nameof(BookingDetails), new { id = input.BookingId });
    }

    // =========================================================================
    // 5. Customer Bookings Archive, Profile & AI Assistant
    // =========================================================================
    // صفحة حجوزاتي وقائمة كافة الطلبات السابقة والحالية
    [HttpGet]
    [Authorize(Roles = IdentitySeeder.RoleClient)]
    public async Task<IActionResult> MyBookings(BookingStatus? status = null, string? filterGroup = null, string? searchQuery = null)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        var vm = await bookingService.GetCustomerBookingsArchiveAsync(customerId, status, filterGroup, searchQuery);
        return View(vm);
    }

    // صفحة الملف الشخصي للعميل والعناوين المسجلة
    [HttpGet]
    [Authorize(Roles = IdentitySeeder.RoleClient)]
    public async Task<IActionResult> Profile()
    {
        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        var vm = await profileService.GetCustomerProfileAsync(customerId);
        return View(vm);
    }

    // زرار حفظ وتعديل بيانات الملف الشخصي
    [HttpPost]
    [Authorize(Roles = IdentitySeeder.RoleClient)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(CustomerProfileViewModel input)
    {
        if (customerProfileValidator != null)
        {
            var result = customerProfileValidator.Validate(input);
            if (!result.IsValid)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
        }

        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        if (!ModelState.IsValid)
        {
            var refreshed = await profileService.GetCustomerProfileAsync(customerId);
            input.SavedAddresses = refreshed.SavedAddresses;
            return View(input);
        }

        var success = await profileService.UpdateProfileAsync(input, customerId);
        if (success)
        {
            TempData["SuccessMessage"] = "تم تحديث البيانات الشخصية بنجاح.";
        }
        else
        {
            TempData["ErrorMessage"] = "تعذر تحديث البيانات.";
        }

        return RedirectToAction(nameof(Profile));
    }

    // زرار إضافة وحفظ عنوان زيارة جديد
    [HttpPost]
    [Authorize(Roles = IdentitySeeder.RoleClient)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAddress(CustomerAddressViewModel input)
    {
        if (customerAddressValidator != null)
        {
            var result = customerAddressValidator.Validate(input);
            if (!result.IsValid)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
        }

        var customerId = await GetCurrentCustomerIdAsync();
        if (!ModelState.IsValid)
        {
            await PopulateViewBagsAsync(customerId);
            var refreshed = await profileService.GetCustomerProfileAsync(customerId);
            return View(nameof(Profile), refreshed);
        }

        if (!string.IsNullOrWhiteSpace(input.StreetDetails))
        {
            await profileService.AddSavedAddressAsync(input, customerId);
            TempData["SuccessMessage"] = "تم حفظ العنوان الجديد بنجاح.";
        }
        return RedirectToAction(nameof(Profile));
    }

    // زرار حذف عنوان من دفتر العناوين المسجلة
    [HttpPost]
    [Authorize(Roles = IdentitySeeder.RoleClient)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAddress(string addressTitle)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        await profileService.DeleteSavedAddressAsync(customerId, addressTitle);
        TempData["SuccessMessage"] = "تم حذف العنوان من دفتر العناوين.";
        return RedirectToAction(nameof(Profile));
    }

    // صفحة مساعد التشخيص الذكي بالذكاء الاصطناعي (AI Support)
    [HttpGet]
    public async Task<IActionResult> Assistant()
    {
        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        return View(new AiDiagnosisViewModel());
    }

    // زرار إرسال صورة العطل والوصف للمساعد الذكي للتشخيص
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Diagnose(string? imageUrl, string? userDescription)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        var result = await profileService.DiagnoseProblemAsync(
            imageUrl ?? "/images/samples/leaking_pipe.jpg", 
            userDescription ?? string.Empty);

        return View(nameof(Assistant), result);
    }
}
