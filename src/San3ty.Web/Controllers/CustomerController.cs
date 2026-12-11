using FluentValidation;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Localization;
using San3ty.Application.Common;
using San3ty.Application.Interfaces.Customer;
using San3ty.Application.Interfaces.Repositories;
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
// كنترولر بوابة العميل: تصفح الخدمات، حجز الفنيين، الدفع وتأكيد العربون، تتبع الحجز، وتقديم التقييمات والشكاوى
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
    IValidator<CustomerAddressViewModel>? customerAddressValidator = null,
    IUserRepository? userRepository = null,
    IHostEnvironment? environment = null) : Controller
{
    private const string CustomerCookieName = "San3ty_CurrentCustomerId";

    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (User.Identity?.IsAuthenticated == true && User.IsInRole(IdentitySeeder.RoleClient) && userManager != null)
        {
            var identityUser = await userManager.GetUserAsync(User);
            var isSuspended = identityUser != null && await userManager.IsLockedOutAsync(identityUser);

            if (!isSuspended && identityUser?.CustomerId.HasValue == true && userRepository != null)
            {
                var domainUser = await userRepository.GetByIdAsync(identityUser.CustomerId.Value);
                if (domainUser != null && domainUser.AccountStatus != AccountStatus.Active)
                {
                    isSuspended = true;
                }
            }

            if (isSuspended)
            {
                await HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);

                if (Request.Headers["Accept"].ToString().Contains("application/json"))
                {
                    context.Result = Json(new { success = false, message = "تم تجميد حسابك من قِبل الإدارة ولا يمكنك إتمام أي طلبات." });
                    return;
                }

                TempData["ErrorMessage"] = "تم تجميد حسابك من قِبل الإدارة ولا يمكنك المتابعة. يرجى التواصل مع الدعم الفني.";
                context.Result = RedirectToAction("Login", "Account");
                return;
            }
        }

        await base.OnActionExecutionAsync(context, next);
    }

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

        if (environment?.IsDevelopment() == true)
        {
            if (Request.Cookies.TryGetValue(CustomerCookieName, out var cookieVal) && int.TryParse(cookieVal, out var id))
            {
                return id;
            }
            var all = await mockService.GetAllMockCustomersAsync();
            return all.FirstOrDefault()?.Id ?? 1;
        }

        return 0;
    }

    private async Task PopulateViewBagsAsync(int currentCustomerId)
    {
        ViewBag.AllCustomers = environment?.IsDevelopment() == true
            ? await mockService.GetAllMockCustomersAsync()
            : new List<Customer>();
        ViewBag.CurrentCustomerId = currentCustomerId;
    }

    // قائمة التبديل السريع بين حسابات العملاء التجريبية (متاحة في بيئة التطوير فقط)
    public async Task<IActionResult> SwitchCustomer(int id)
    {
        if (environment == null || !environment.IsDevelopment())
        {
            return NotFound();
        }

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

    // توجيه تلقائي من مسار الفنيين Technicians إلى صفحة البحث وفلترة الفنيين Search
    [HttpGet]
    public IActionResult Technicians(string? specialty, string? governorate, string? district)
        => RedirectToAction(nameof(Search), new { specialty, governorate, district });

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
    // أكشن إرسال طلب حجز الخدمة وحفظ الموقع الجغرافي والموعد والانتقال لصفحة سداد العربون (Checkout)
    [HttpPost]
    [Authorize(Roles = IdentitySeeder.RoleClient)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Book(CreateBookingViewModel input)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        await PopulateViewBagsAsync(customerId);

        // معالجة خط العرض وخط الطول بصيغة InvariantCulture لمنع أخطاء التنسيق الإقليمي (. / , / ٫)
        if (Request.Form.TryGetValue("Latitude", out var rawLat) && !string.IsNullOrWhiteSpace(rawLat))
        {
            var cleanLat = rawLat.ToString().Replace(',', '.').Replace('٫', '.').Trim();
            if (double.TryParse(cleanLat, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var parsedLat))
            {
                input.Latitude = parsedLat;
            }
        }
        ModelState.Remove(nameof(input.Latitude));

        if (Request.Form.TryGetValue("Longitude", out var rawLng) && !string.IsNullOrWhiteSpace(rawLng))
        {
            var cleanLng = rawLng.ToString().Replace(',', '.').Replace('٫', '.').Trim();
            if (double.TryParse(cleanLng, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var parsedLng))
            {
                input.Longitude = parsedLng;
            }
        }
        ModelState.Remove(nameof(input.Longitude));

        // إذا لم يكن الموعد محدداً أو في الماضي، نعتمد أول موعد متاح تلقائياً لتسهيل الحجز
        if (input.PreferredDate <= DateTime.UtcNow)
        {
            var formVm = await bookingService.GetBookingFormAsync(input.TechnicianId, customerId);
            if (formVm?.AvailableSlots.Any() == true)
            {
                input.PreferredDate = formVm.AvailableSlots.First();
                ModelState.Remove(nameof(input.PreferredDate));
            }
        }

        if (createBookingValidator != null)
        {
            var result = createBookingValidator.Validate(input);
            if (!result.IsValid)
            {
                foreach (var error in result.Errors)
                {
                    // لا نضيف خطأ على الموعد إذا تم تصحيحه تلقائياً
                    if (error.PropertyName == nameof(input.PreferredDate) && input.PreferredDate > DateTime.UtcNow)
                        continue;
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
                }
            }
        }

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
            TempData["SuccessMessage"] = "تم إرسال طلب الحجز للفني بنجاح! طلبك الآن قيد مراجعة الفني وبانتظار موافقته على الموعد لتأكيد الحجز.";
            return RedirectToAction(nameof(BookingDetails), new { id = bookingId });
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

        if (vm.Status == BookingStatus.Pending)
        {
            TempData["InfoMessage"] = "طلب الحجز ما زال قيد مراجعة الفني. سيتم تفعيل صفحة سداد العربون فور موافقة الفني على الموعد.";
            return RedirectToAction(nameof(BookingDetails), new { id = bookingId });
        }

        if (vm.Status == BookingStatus.Confirmed || vm.Status == BookingStatus.InProgress || vm.Status == BookingStatus.Completed)
        {
            TempData["InfoMessage"] = "تم سداد العربون وتأكيد هذا الحجز مسبقاً.";
            return RedirectToAction(nameof(BookingDetails), new { id = bookingId });
        }

        if (vm.Status == BookingStatus.Rejected)
        {
            TempData["ErrorMessage"] = "اعتذر الفني عن هذا الحجز لعدم التفرغ. يمكنك اختيار فني بديل متاح فوراً.";
            return RedirectToAction(nameof(BookingDetails), new { id = bookingId });
        }

        return View(vm);
    }

    // أكشن إنشاء جلسة سداد رسمية عبر Stripe Checkout Session بعد التحقق الصارم في الباك إند
    [HttpPost]
    [Authorize(Roles = IdentitySeeder.RoleClient)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCheckoutSession(int bookingId)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        var location = ExtractPaymentLocation();

        if (location == null)
        {
            if (Request.Headers["Accept"].ToString().Contains("application/json"))
                return Json(new { success = false, message = "يجب السماح بالوصول لموقعك الجغرافي (GPS) للتحقق الأمني من نطاق الخدمة قبل إنشاء جلسة الدفع." });

            TempData["ErrorMessage"] = "يجب السماح بالوصول لموقعك الجغرافي (GPS) للتحقق الأمني من نطاق الخدمة قبل إنشاء جلسة الدفع.";
            return RedirectToAction(nameof(Checkout), new { bookingId });
        }

        var successUrl = Url.Action(nameof(CheckoutSuccess), "Customer", new { bookingId }, Request.Scheme) 
            ?? $"{Request.Scheme}://{Request.Host}/Customer/CheckoutSuccess?bookingId={bookingId}";
        if (!successUrl.Contains("session_id"))
        {
            successUrl = successUrl.Contains("?") ? $"{successUrl}&session_id={{CHECKOUT_SESSION_ID}}" : $"{successUrl}?session_id={{CHECKOUT_SESSION_ID}}";
        }

        var cancelUrl = Url.Action(nameof(Checkout), "Customer", new { bookingId }, Request.Scheme) 
            ?? $"{Request.Scheme}://{Request.Host}/Customer/Checkout?bookingId={bookingId}";

        var (success, errorMessage, checkoutUrl, sessionId) = await bookingService.CreateDepositCheckoutSessionAsync(
            bookingId,
            customerId,
            location,
            successUrl,
            cancelUrl);

        if (!success || string.IsNullOrEmpty(checkoutUrl))
        {
            if (Request.Headers["Accept"].ToString().Contains("application/json"))
                return Json(new { success = false, message = errorMessage ?? "تعذر إنشاء جلسة سداد معتمدة من Stripe." });

            TempData["ErrorMessage"] = errorMessage ?? "تعذر إنشاء جلسة سداد معتمدة من Stripe.";
            return RedirectToAction(nameof(Checkout), new { bookingId });
        }

        if (Request.Headers["Accept"].ToString().Contains("application/json"))
        {
            return Json(new { success = true, checkoutUrl, sessionId });
        }

        return Redirect(checkoutUrl);
    }

    // صفحة العودة بعد الدفع في Stripe Checkout - لا يتم الوثوق بالـ URL بل يتم التحقق الصارم من حالة الجلسة من Stripe
    [HttpGet]
    [Authorize(Roles = IdentitySeeder.RoleClient)]
    public async Task<IActionResult> CheckoutSuccess(int bookingId, [FromQuery(Name = "session_id")] string? sessionId)
    {
        var customerId = await GetCurrentCustomerIdAsync();

        if (string.IsNullOrWhiteSpace(sessionId))
        {
            TempData["ErrorMessage"] = "معرف جلسة الدفع مفقود أو غير صالح. لا يمكن تأكيد السداد.";
            return RedirectToAction(nameof(Checkout), new { bookingId });
        }

        // فحص وتأكيد الدفع رسمياً عبر سيرفرات Stripe فقط (Do NOT trust the success redirect page)
        var (success, errorMessage) = await bookingService.ProcessStripeCheckoutCompletedAsync(sessionId);

        if (!success)
        {
            TempData["ErrorMessage"] = errorMessage ?? "لم يتم التحقق من سداد العملية بنجاح من Stripe بعد. يرجى الانتظار لحين تأكيد المعاملة.";
            return RedirectToAction(nameof(Checkout), new { bookingId });
        }

        TempData["SuccessMessage"] = "تم التحقق من نجاح سداد العربون رسمياً عبر Stripe! تم تأكيد الموعد وإخطار الفني.";
        return RedirectToAction(nameof(BookingDetails), new { id = bookingId });
    }

    // أكشن تأكيد سداد عربون الكشف إلكترونياً بالبطاقة البنكية مع التحقق الجغرافي الصارم (Geolocation Verification)
    [HttpPost]
    [Authorize(Roles = IdentitySeeder.RoleClient)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmDepositPayment(int bookingId, string paymentMethod)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        var location = ExtractPaymentLocation();

        if (location == null)
        {
            TempData["ErrorMessage"] = "يجب السماح بالوصول لموقعك الجغرافي (GPS) للتحقق الأمني من نطاق الخدمة قبل إتمام سداد العربون. لا يمكن إتمام العملية بدون موقع مؤكد.";
            return RedirectToAction(nameof(Checkout), new { bookingId });
        }

        if (string.Equals(paymentMethod, "CreditCard", StringComparison.OrdinalIgnoreCase))
        {
            if (!ValidateCreditCardDetails(out var cardError))
            {
                TempData["ErrorMessage"] = cardError;
                return RedirectToAction(nameof(Checkout), new { bookingId });
            }
        }

        var (success, errorMessage) = await bookingService.ConfirmBookingDepositPaymentAsync(bookingId, paymentMethod, customerId, location);

        if (!success)
        {
            TempData["ErrorMessage"] = errorMessage ?? "فشل تأكيد سداد العربون. يرجى التأكد من التواجد بالقرب من موقع الخدمة والمحاولة مرة أخرى.";
            return RedirectToAction(nameof(Checkout), new { bookingId });
        }

        TempData["SuccessMessage"] = "تم سداد عربون الكشف وتأكيد الموعد رسمياً! تم إبلاغ الفني بتأكيد الحجز وبدء الاستعداد للزيارة.";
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

    // زرار موافقة العميل على الموعد البديل المقترح من الفني
    [HttpPost]
    [Authorize(Roles = IdentitySeeder.RoleClient)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AcceptReschedule(int bookingId)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        var success = await bookingService.AcceptRescheduleAsync(bookingId, customerId);

        if (!success)
        {
            TempData["ErrorMessage"] = "تعذر تأكيد الموعد الجديد. تأكد من أن الحجز ما زال في انتظار الرد.";
        }
        else
        {
            TempData["SuccessMessage"] = "تمت الموافقة على الموعد البديل بنجاح! يمكنك الآن المتابعة لإتمام الخطوة التالية.";
        }

        return RedirectToAction(nameof(BookingDetails), new { id = bookingId });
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

    // أكشن سداد متبقي الفاتورة إلكترونياً بالبطاقة البنكية مع التحقق الجغرافي الصارم (Geolocation Verification)
    [HttpPost]
    [Authorize(Roles = IdentitySeeder.RoleClient)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PayInvoice(int bookingId, string paymentMethod)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        var location = ExtractPaymentLocation();

        if (location == null)
        {
            TempData["ErrorMessage"] = "يجب السماح بالوصول لموقعك الجغرافي (GPS) للتحقق الأمني من نطاق الخدمة قبل سداد متبقي الفاتورة وتفعيل الضمان.";
            return RedirectToAction(nameof(Invoice), new { bookingId });
        }

        if (string.Equals(paymentMethod, "CreditCard", StringComparison.OrdinalIgnoreCase))
        {
            if (!ValidateCreditCardDetails(out var cardError))
            {
                TempData["ErrorMessage"] = cardError;
                return RedirectToAction(nameof(Invoice), new { bookingId });
            }
        }

        var (success, errorMessage) = await invoiceService.PayInvoiceRemainingBalanceAsync(bookingId, paymentMethod, customerId, location);

        if (!success)
        {
            TempData["ErrorMessage"] = errorMessage ?? "فشل سداد متبقي الفاتورة. يرجى التأكد من التواجد بالقرب من موقع الخدمة والمحاولة مرة أخرى.";
            return RedirectToAction(nameof(Invoice), new { bookingId });
        }

        TempData["SuccessMessage"] = "تم التحقق من موقعك وسداد الفاتورة بالكامل بنجاح وبدء سريان فترة الضمان لمدة 7 أيام!";
        return RedirectToAction(nameof(BookingDetails), new { id = bookingId });
    }

    /// <summary>
    /// Helper to safely extract and parse geolocation parameters from payment form submission.
    /// Invariant to culture/locales and protects against missing/tampered direct submissions.
    /// </summary>
    private PaymentLocationDto? ExtractPaymentLocation()
    {
        var latStr = Request.Form["latitude"].FirstOrDefault() ?? Request.Form["Latitude"].FirstOrDefault();
        var lngStr = Request.Form["longitude"].FirstOrDefault() ?? Request.Form["Longitude"].FirstOrDefault();
        var accStr = Request.Form["accuracy"].FirstOrDefault() ?? Request.Form["Accuracy"].FirstOrDefault();
        var timeStr = Request.Form["timestamp"].FirstOrDefault() ?? Request.Form["Timestamp"].FirstOrDefault();

        if (string.IsNullOrWhiteSpace(latStr) || string.IsNullOrWhiteSpace(lngStr))
        {
            return null;
        }

        latStr = latStr.Replace(',', '.').Replace('٫', '.').Trim();
        lngStr = lngStr.Replace(',', '.').Replace('٫', '.').Trim();

        if (!double.TryParse(latStr, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var lat) ||
            !double.TryParse(lngStr, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var lng))
        {
            return null;
        }

        double? accuracy = null;
        if (!string.IsNullOrWhiteSpace(accStr))
        {
            accStr = accStr.Replace(',', '.').Replace('٫', '.').Trim();
            if (double.TryParse(accStr, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var acc))
            {
                accuracy = acc;
            }
        }

        long? timestamp = null;
        if (!string.IsNullOrWhiteSpace(timeStr) && long.TryParse(timeStr.Trim(), out var ts))
        {
            timestamp = ts;
        }

        return new PaymentLocationDto
        {
            Latitude = lat,
            Longitude = lng,
            Accuracy = accuracy,
            Timestamp = timestamp
        };
    }

    /// <summary>
    /// التحقق الصارم من استيفاء بيانات البطاقة البنكية في الدفع الإلكتروني
    /// </summary>
    private bool ValidateCreditCardDetails(out string? error)
    {
        error = null;
        var cardNum = (Request.Form["cardNumber"].FirstOrDefault() ?? "").Replace(" ", "").Trim();
        var cardExp = (Request.Form["cardExpiry"].FirstOrDefault() ?? "").Trim();
        var cardCvc = (Request.Form["cardCvc"].FirstOrDefault() ?? "").Trim();

        // فحص وجود الحقول وعدم فراغها
        if (string.IsNullOrWhiteSpace(cardNum) || string.IsNullOrWhiteSpace(cardExp) || string.IsNullOrWhiteSpace(cardCvc))
        {
            error = "يرجى استكمال وإدخال بيانات البطاقة البنكية (رقم البطاقة، تاريخ الانتهاء، ورمز الأمان CVC).";
            return false;
        }

        // فحص رقم البطاقة (16 رقماً)
        if (cardNum.Length < 15 || cardNum.Length > 19 || !cardNum.All(char.IsDigit))
        {
            error = "رقم البطاقة البنكية غير صالح. يجب أن يتكون من 16 رقماً.";
            return false;
        }

        // فحص تاريخ الانتهاء (MM/YY)
        var expParts = cardExp.Split('/');
        if (expParts.Length != 2 || !int.TryParse(expParts[0], out var month) || !int.TryParse(expParts[1], out var yearSuffix))
        {
            error = "تاريخ انتهاء البطاقة غير صحيح. الصيغة المطلوبة هي شهر/سنة (مثال: 12/28).";
            return false;
        }

        if (month < 1 || month > 12)
        {
            error = "شهر انتهاء البطاقة غير صحيح (يجب أن يكون بين 1 و 12).";
            return false;
        }

        var fullYear = 2000 + yearSuffix;
        var now = DateTime.UtcNow;
        if (fullYear < now.Year || (fullYear == now.Year && month < now.Month))
        {
            error = "البطاقة البنكية المدخلة منتهية الصلاحية.";
            return false;
        }

        // فحص رمز الأمان (3 إلى 4 أرقام)
        if (cardCvc.Length < 3 || cardCvc.Length > 4 || !cardCvc.All(char.IsDigit))
        {
            error = "رمز الأمان (CVC) غير صحيح. يجب أن يتكون من 3 أو 4 أرقام.";
            return false;
        }

        return true;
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
