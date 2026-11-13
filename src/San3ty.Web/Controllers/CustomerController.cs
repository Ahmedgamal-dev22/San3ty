using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using San3ty.Application.Interfaces.Customer;
using San3ty.Application.ViewModels.Customer;
using San3ty.Domain.Entities.Models;
using San3ty.Domain.Enums;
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
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        var vm = await catalogService.GetHomeCatalogAsync();
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Search(
        string? specialty,
        string? governorate,
        string? district,
        decimal? maxFee,
        decimal? minRating,
        bool availableTodayOnly = false,
        string? searchQuery = null)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        var vm = await catalogService.SearchTechniciansAsync(
            specialty, governorate, district, maxFee, minRating, availableTodayOnly, searchQuery);
        return View(vm);
    }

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
    [HttpGet]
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

    [HttpPost]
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

    [HttpGet]
    public async Task<IActionResult> Checkout(int bookingId)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        var vm = await bookingService.GetCheckoutDetailsAsync(bookingId, customerId);
        if (vm == null)
        {
            TempData["ErrorMessage"] = "تفاصيل الحجز غير متوفرة أو تم إلغاؤه.";
            return RedirectToAction(nameof(MyBookings));
        }

        return View(vm);
    }

    [HttpPost]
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
    [HttpGet]
    public async Task<IActionResult> BookingDetails(int id)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        var vm = await bookingService.GetBookingTrackingDetailsAsync(id, customerId);
        if (vm == null)
        {
            TempData["ErrorMessage"] = "طلب الحجز غير موجود.";
            return RedirectToAction(nameof(MyBookings));
        }

        return View(vm);
    }

    [HttpPost]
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

    [HttpGet]
    public async Task<IActionResult> ExtraCost(int bookingId)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        var vm = await invoiceService.GetExtraCostDetailsAsync(bookingId, customerId);
        if (vm == null)
        {
            TempData["ErrorMessage"] = "لا توجد مصاريف إضافية معلقة لهذا الحجز.";
            return RedirectToAction(nameof(BookingDetails), new { id = bookingId });
        }

        return View(vm);
    }

    [HttpPost]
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

    [HttpGet]
    public async Task<IActionResult> Invoice(int bookingId)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        var vm = await invoiceService.GetInvoiceDetailsAsync(bookingId, customerId);
        if (vm == null)
        {
            TempData["ErrorMessage"] = "الفاتورة غير متوفرة لهذا الحجز حالياً.";
            return RedirectToAction(nameof(BookingDetails), new { id = bookingId });
        }

        return View(vm);
    }

    [HttpPost]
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
    [HttpGet]
    public async Task<IActionResult> RateBooking(int bookingId)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        var vm = await supportService.GetReviewFormAsync(bookingId, customerId);
        if (vm == null)
        {
            TempData["ErrorMessage"] = "لا يمكن تقييم هذا الحجز (قد يكون تم تقييمه بالفعل أو غير مكتمل).";
            return RedirectToAction(nameof(BookingDetails), new { id = bookingId });
        }

        return View(vm);
    }

    [HttpPost]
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

    [HttpGet]
    public async Task<IActionResult> WarrantyRequest(int invoiceItemId)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        var vm = await supportService.GetWarrantyClaimFormAsync(invoiceItemId, customerId);
        if (vm == null)
        {
            TempData["ErrorMessage"] = "لا يوجد بند خاضع للضمان أو انتهت فترة الضمان المحددة (7 أيام).";
            return RedirectToAction(nameof(MyBookings));
        }

        return View(vm);
    }

    [HttpPost]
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

    [HttpGet]
    public async Task<IActionResult> FileComplaint(int bookingId)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        var vm = await supportService.GetComplaintFormAsync(bookingId, customerId);
        if (vm == null)
        {
            TempData["ErrorMessage"] = "طلب الحجز غير صالح لتقديم شكوى.";
            return RedirectToAction(nameof(BookingDetails), new { id = bookingId });
        }

        return View(vm);
    }

    [HttpPost]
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
            TempData["ErrorMessage"] = "تعذر تسجيل الشكوى.";
            return RedirectToAction(nameof(BookingDetails), new { id = input.BookingId });
        }

        TempData["SuccessMessage"] = "تم تصعيد الشكوى لإدارة صنعتي وسيتم مراجعتها واتخاذ الإجراء اللازم فوراً.";
        return RedirectToAction(nameof(BookingDetails), new { id = input.BookingId });
    }

    // =========================================================================
    // 5. Customer Bookings Archive, Profile & AI Assistant
    // =========================================================================
    [HttpGet]
    public async Task<IActionResult> MyBookings(BookingStatus? status)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        var vm = await bookingService.GetCustomerBookingsArchiveAsync(customerId, status);
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        var vm = await profileService.GetCustomerProfileAsync(customerId);
        return View(vm);
    }

    [HttpPost]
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

    [HttpPost]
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

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAddress(string addressTitle)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        await profileService.DeleteSavedAddressAsync(customerId, addressTitle);
        TempData["SuccessMessage"] = "تم حذف العنوان من دفتر العناوين.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    public async Task<IActionResult> Assistant()
    {
        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        return View(new AiDiagnosisViewModel());
    }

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
