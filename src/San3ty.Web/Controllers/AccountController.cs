using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using San3ty.Application.Interfaces.Notifications;
using San3ty.Application.Interfaces.Storage;
using San3ty.Application.ViewModels.Account;
using San3ty.Domain.Entities.Models;
using San3ty.Domain.Enums;
using San3ty.Infrastructure.Data;

namespace San3ty.Web.Controllers;

/// <summary>
/// AccountController manages User Authentication, Registration, and Session management
/// using Microsoft Identity Package as specified in the DEPI Course Architecture.
/// Includes Security Features: Password Reset, Email Confirmation, Two-Factor Authentication (OTP), and Google OAuth 2.0 External Login.
/// </summary>
// كنترولر إدارة الحسابات، تسجيل الدخول، إنشاء الحساب، استرجاع كلمة المرور، والمصادقة بحساب Google
public class AccountController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    RoleManager<IdentityRole> roleManager,
    AppDbContext context,
    IConfiguration configuration,
    IHttpClientFactory httpClientFactory,
    IEmailService emailService,
    IDataProtectionProvider dataProtectionProvider,
    IHostEnvironment environment,
    ILogger<AccountController> logger,
    IFileUploadService? fileUploadService = null,
    IWebHostEnvironment? webHostEnvironment = null) : Controller
{
    private const string GoogleStateCookieName = "San3ty.GoogleOAuthState";
    // =========================================================================
    // 1. Registration (Sign Up)
    // =========================================================================

    // صفحة إنشاء حساب جديد (عميل أو فني)
    [HttpGet]
    public async Task<IActionResult> Register(string? role = "Client")
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToDefaultDashboard();
        }

        ViewBag.Services = await context.Services.Where(s => s.IsActive).ToListAsync();
        var model = new RegisterViewModel
        {
            Role = string.Equals(role, "Provider", StringComparison.OrdinalIgnoreCase) ? "Provider" : "Client"
        };
        return View(model);
    }

    // زرار تأكيد تسجيل الحساب الجديد في قاعدة البيانات
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(
        RegisterViewModel model,
        IFormFile? personalPhotoFile = null,
        IFormFile? nationalIdFile = null,
        IFormFile? criminalRecordFile = null)
    {
        var userRole = model.Role == "Provider" ? IdentitySeeder.RoleProvider : IdentitySeeder.RoleClient;

        // Pre-validate uploaded verification documents for Providers before creating accounts
        if (userRole == IdentitySeeder.RoleProvider && fileUploadService != null)
        {
            var filesToCheck = new (IFormFile? File, string FieldName)[]
            {
                (personalPhotoFile, "personalPhotoFile"),
                (nationalIdFile, "nationalIdFile"),
                (criminalRecordFile, "criminalRecordFile")
            };

            foreach (var (file, fieldName) in filesToCheck)
            {
                if (file is { Length: > 0 })
                {
                    await using var stream = file.OpenReadStream();
                    var (isValid, errMsg) = fileUploadService.ValidateImage(file.FileName, file.ContentType, file.Length, stream);
                    if (!isValid)
                    {
                        ModelState.AddModelError(fieldName, errMsg ?? "ملف الصورة غير صالح.");
                    }
                }
            }
        }

        if (ModelState.IsValid)
        {
            var existingUser = await userManager.FindByEmailAsync(model.Email);
            if (existingUser != null)
            {
                ModelState.AddModelError("Email", "هذا البريد الإلكتروني مسجل بالفعل لدينا");
                ViewBag.Services = await context.Services.Where(s => s.IsActive).ToListAsync();
                return View(model);
            }

            if (!string.IsNullOrWhiteSpace(model.PhoneNumber) &&
                await context.Users.AnyAsync(u => u.PhoneNumber == model.PhoneNumber))
            {
                ModelState.AddModelError("PhoneNumber", "رقم الهاتف المحمول مسجل بالفعل لحساب آخر");
                ViewBag.Services = await context.Services.Where(s => s.IsActive).ToListAsync();
                return View(model);
            }

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FullName = model.FullName,
                PhoneNumber = model.PhoneNumber,
                Address = $"{model.Governorate} - {model.District} - {model.AddressDetails}".Trim(' ', '-'),
                UserType = userRole,
                EmailConfirmed = true
            };

            // Save in DB via UserManager (Password is hashed automatically)
            var result = await userManager.CreateAsync(user, model.Password);
            if (result.Succeeded)
            {
                // Ensure role exists and assign user to role
                if (!await roleManager.RoleExistsAsync(userRole))
                {
                    await roleManager.CreateAsync(new IdentityRole(userRole));
                }
                await userManager.AddToRoleAsync(user, userRole);

                // Link to Domain Profile Models (Customer or Technician)
                if (userRole == IdentitySeeder.RoleClient)
                {
                    var customer = new Customer
                    {
                        FullName = model.FullName,
                        Email = model.Email,
                        PhoneNumber = model.PhoneNumber,
                        Governorate = model.Governorate,
                        District = model.District,
                        AddressDetails = model.AddressDetails,
                        AccountStatus = AccountStatus.Active,
                        IsEmailVerified = true,
                        CreatedAt = DateTime.UtcNow
                    };
                    context.Customers.Add(customer);
                    await context.SaveChangesAsync();

                    user.CustomerId = customer.Id;
                    await userManager.UpdateAsync(user);
                }
                else if (userRole == IdentitySeeder.RoleProvider)
                {
                    var technician = new Technician
                    {
                        FullName = model.FullName,
                        Email = model.Email,
                        PhoneNumber = model.PhoneNumber,
                        ServiceId = model.ServiceId ?? (await context.Services.FirstOrDefaultAsync())?.Id ?? 1,
                        YearsOfExperience = model.YearsOfExperience,
                        VerificationStatus = VerificationStatus.Pending,
                        AccountStatus = AccountStatus.Active,
                        IsEmailVerified = true,
                        CreatedAt = DateTime.UtcNow,
                        Wallet = new Wallet
                        {
                            Balance = 0m,
                            UpdatedAt = DateTime.UtcNow
                        }
                    };
                    context.Technicians.Add(technician);
                    await context.SaveChangesAsync();

                    if (fileUploadService != null && webHostEnvironment != null)
                    {
                        var docsToSave = new (IFormFile? File, DocumentType DocType)[]
                        {
                            (personalPhotoFile, DocumentType.PersonalPhoto),
                            (nationalIdFile, DocumentType.NationalId),
                            (criminalRecordFile, DocumentType.CriminalRecord)
                        };

                        var savedAny = false;
                        foreach (var (file, docType) in docsToSave)
                        {
                            if (file is { Length: > 0 })
                            {
                                await using var stream = file.OpenReadStream();
                                var (ok, relativeUrl, _) = await fileUploadService.SaveImageAsync(
                                    stream, file.FileName, file.ContentType, file.Length,
                                    webHostEnvironment.WebRootPath, $"technicians/{technician.Id}");
                                if (ok && !string.IsNullOrWhiteSpace(relativeUrl))
                                {
                                    context.TechnicianDocuments.Add(new TechnicianDocument
                                    {
                                        TechnicianId = technician.Id,
                                        DocumentType = docType,
                                        FileUrl = relativeUrl,
                                        UploadedAt = DateTime.UtcNow,
                                        ReviewStatus = DocReviewStatus.Pending
                                    });
                                    if (docType == DocumentType.PersonalPhoto)
                                    {
                                        technician.ProfilePhotoUrl = relativeUrl;
                                    }
                                    savedAny = true;
                                }
                            }
                        }

                        if (savedAny)
                        {
                            await context.SaveChangesAsync();
                        }
                    }

                    user.TechnicianId = technician.Id;
                    await userManager.UpdateAsync(user);
                }

                // Sign in user with cookie authentication
                await signInManager.SignInAsync(user, isPersistent: false);
                TempData["SuccessMessage"] = $"أهلاً بك يا {user.FullName}! تم إنشاء حسابك وتسجيل دخولك بنجاح.";

                if (userRole == IdentitySeeder.RoleProvider)
                {
                    return RedirectToAction("Dashboard", "Technician");
                }
                return RedirectToAction("Index", "Customer");
            }

            // Identity error propagation to ModelState
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }
        }

        ViewBag.Services = await context.Services.Where(s => s.IsActive).ToListAsync();
        return View(model);
    }

    // =========================================================================
    // 2. Authentication (Login)
    // =========================================================================

    // صفحة تسجيل الدخول للمستخدمين المسجلين
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToDefaultDashboard();
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    // زرار فحص بيانات الدخول وكتابة كوكي الجلسة
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (ModelState.IsValid)
        {
            var user = await userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                ModelState.AddModelError("", "البريد الإلكتروني أو كلمة المرور غير صحيحة");
                return View(model);
            }

            if (await IsAccountSuspendedAsync(user))
            {
                ModelState.AddModelError("", "تم تجميد هذا الحساب من قِبل الإدارة ولا يمكن تسجيل الدخول حالياً. يرجى التواصل مع الدعم الفني.");
                return View(model);
            }

            var result = await signInManager.PasswordSignInAsync(
                user.UserName!,
                model.Password,
                isPersistent: model.RememberMe,
                lockoutOnFailure: true);

            if (result.IsLockedOut)
            {
                ModelState.AddModelError("", "تم إيقاف تسجيل الدخول مؤقتاً بسبب تكرار المحاولات الخاطئة. يرجى المحاولة بعد عدة دقائق.");
                return View(model);
            }

            if (result.RequiresTwoFactor)
            {
                return RedirectToAction(nameof(VerifyTwoFactor), new { ReturnUrl = returnUrl, RememberMe = model.RememberMe });
            }

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = $"تم تسجيل الدخول بنجاح! مرحباً بك يا {user.FullName}";
                return await HandleRoleRedirectAsync(user, returnUrl);
            }

            ModelState.AddModelError("", "البريد الإلكتروني أو كلمة المرور غير صحيحة");
        }

        return View(model);
    }

    // =========================================================================
    // 3. Session Termination (Logout)
    // =========================================================================

    // زرار تسجيل الخروج وإنهاء الكوكي
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        TempData["SuccessMessage"] = "تم تسجيل الخروج بنجاح. ننتظر زيارتك القادمة!";
        return RedirectToAction("Login", "Account");
    }

    // =========================================================================
    // 4. Access Denied
    // =========================================================================

    // صفحة رفض الوصول لعدم كفاية الصلاحيات
    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }

    // =========================================================================
    // 5. Bonus Feature 1: Password Reset (نسيت كلمة المرور وتعيين كلمة مرور جديدة)
    // =========================================================================

    // صفحة طلب استرجاع كلمة المرور وإرسال الرابط للإيميل
    [HttpGet]
    public IActionResult ForgotPassword()
    {
        return View(new ForgotPasswordViewModel());
    }

    // زرار إرسال رابط إعادة تعيين كلمة المرور عبر الإيميل
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (ModelState.IsValid)
        {
            var user = await userManager.FindByEmailAsync(model.Email);
            if (user != null)
            {
                var token = await userManager.GeneratePasswordResetTokenAsync(user);
                var resetLink = Url.Action(nameof(ResetPassword), "Account", new { email = user.Email, token }, Request.Scheme);

                var safeName = System.Net.WebUtility.HtmlEncode(user.FullName);
                var safeLink = System.Net.WebUtility.HtmlEncode(resetLink ?? string.Empty);
                var htmlBody = $"<div dir=\"rtl\" style=\"font-family:Arial,sans-serif\"><h2>إعادة تعيين كلمة المرور - منصة صنعتي</h2><p>مرحباً {safeName}،</p><p>اضغط على الرابط التالي لتعيين كلمة مرور جديدة لحسابك:</p><p><a href=\"{safeLink}\">تعيين كلمة المرور الجديدة</a></p></div>";

                var (sent, _) = await emailService.SendEmailAsync(user.Email!, "استرجاع كلمة المرور - منصة صنعتي", htmlBody);
                if (!sent)
                {
                    logger.LogWarning("Password reset link generated for {Email}, but SMTP is not configured.", user.Email);
                }

                // Expose link ONLY in Development when SMTP is not configured; NEVER in Production
                ViewBag.ResetLink = environment.IsDevelopment() && !sent ? resetLink : null;
                ViewBag.EmailSent = sent || environment.IsDevelopment();
                ViewBag.SmtpConfigured = sent;
                ViewBag.FullName = user.FullName;

                if (!sent && !environment.IsDevelopment())
                {
                    ModelState.AddModelError("", "خدمة إرسال البريد الإلكتروني غير مهيأة حالياً. يرجى التواصل مع إدارة المنصة.");
                    return View(model);
                }

                return View(model);
            }

            // Friendly message without leaking user existence
            ViewBag.EmailSent = true;
            ViewBag.ResetLink = null;
            return View(model);
        }

        return View(model);
    }

    // صفحة إدخال كلمة المرور الجديدة وتأكيدها بعد فتح الرابط
    [HttpGet]
    public IActionResult ResetPassword(string? email, string? token)
    {
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(token))
        {
            TempData["ErrorMessage"] = "رابط استرجاع كلمة المرور غير صالح أو منتهي الصلاحية.";
            return RedirectToAction(nameof(Login));
        }

        return View(new ResetPasswordViewModel
        {
            Email = email,
            Token = token
        });
    }

    // زرار حفظ وتحديث كلمة المرور الجديدة في قاعدة البيانات
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await userManager.FindByEmailAsync(model.Email);
        if (user == null)
        {
            TempData["SuccessMessage"] = "تم تحديث كلمة المرور بنجاح! يمكنك الآن تسجيل الدخول.";
            return RedirectToAction(nameof(Login));
        }

        var result = await userManager.ResetPasswordAsync(user, model.Token, model.NewPassword);
        if (result.Succeeded)
        {
            TempData["SuccessMessage"] = "تم إعادة تعيين كلمة المرور بنجاح! يمكنك الآن تسجيل الدخول بكلمة المرور الجديدة.";
            return RedirectToAction(nameof(Login));
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError("", error.Description);
        }

        return View(model);
    }

    // =========================================================================
    // 6. Bonus Feature 2: Email Confirmation (تأكيد البريد الإلكتروني)
    // =========================================================================

    // صفحة تأكيد وتفعيل البريد الإلكتروني لحساب المستخدم
    [HttpGet]
    public async Task<IActionResult> ConfirmEmail(string? userId, string? token)
    {
        if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(token))
        {
            ViewBag.IsSuccess = false;
            ViewBag.Message = "رابط تفعيل البريد الإلكتروني غير صالح أو غير مكتمل.";
            return View();
        }

        var user = await userManager.FindByIdAsync(userId);
        if (user == null)
        {
            ViewBag.IsSuccess = false;
            ViewBag.Message = "المستخدم غير موجود.";
            return View();
        }

        var result = await userManager.ConfirmEmailAsync(user, token);
        if (result.Succeeded)
        {
            // Sync with domain profile
            if (user.CustomerId.HasValue)
            {
                var customer = await context.Customers.FindAsync(user.CustomerId.Value);
                if (customer != null) customer.IsEmailVerified = true;
            }
            else if (user.TechnicianId.HasValue)
            {
                var tech = await context.Technicians.FindAsync(user.TechnicianId.Value);
                if (tech != null) tech.IsEmailVerified = true;
            }
            await context.SaveChangesAsync();

            ViewBag.IsSuccess = true;
            ViewBag.Message = $"مرحباً بك يا {user.FullName}! تم تأكيد بريدك الإلكتروني بنجاح.";
        }
        else
        {
            ViewBag.IsSuccess = false;
            ViewBag.Message = "فشل تأكيد البريد الإلكتروني أو انتهت صلاحية الرابط.";
        }

        return View();
    }

    // =========================================================================
    // 7. Bonus Feature 3: Two-Factor Authentication (المصادقة الثنائية OTP)
    // =========================================================================

    // صفحة إدخال رمز الأمان للتحقق الثنائي (OTP)
    [HttpGet]
    public async Task<IActionResult> VerifyTwoFactor(bool rememberMe, string? returnUrl = null)
    {
        var user = await signInManager.GetTwoFactorAuthenticationUserAsync();
        if (user == null)
        {
            TempData["ErrorMessage"] = "انتهت جلسة تسجيل الدخول، يرجى المحاولة مرة أخرى.";
            return RedirectToAction(nameof(Login));
        }

        // Generate 6-digit verification token and deliver via email
        var token = await userManager.GenerateTwoFactorTokenAsync(user, "Email");
        var safeName = System.Net.WebUtility.HtmlEncode(user.FullName);
        var htmlBody = $"<div dir=\"rtl\" style=\"font-family:Arial,sans-serif\"><h2>رمز المصادقة الثنائية - صنعتي</h2><p>مرحباً {safeName}،</p><p>رمز التحقق الخاص بك هو: <strong style=\"font-size:20px;letter-spacing:4px\">{token}</strong></p></div>";
        var (sent, _) = await emailService.SendEmailAsync(user.Email!, "رمز المصادقة الثنائية (OTP) - منصة صنعتي", htmlBody);

        if (!sent && !environment.IsDevelopment())
        {
            logger.LogError("Two-factor OTP could not be delivered for {Email} because SMTP is not configured.", user.Email);
            TempData["ErrorMessage"] = "تعذر إرسال رمز التحقق لبريدك الإلكتروني لعدم تهيئة خدمة البريد (SMTP).";
            return RedirectToAction(nameof(Login));
        }

        var model = new VerifyTwoFactorViewModel
        {
            RememberMe = rememberMe,
            ReturnUrl = returnUrl,
            SimulatedCode = environment.IsDevelopment() && !sent ? token : null
        };

        return View(model);
    }

    // زرار فحص كود الأمان وتأكيد تسجيل الدخول الثنائي
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyTwoFactor(VerifyTwoFactorViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await signInManager.GetTwoFactorAuthenticationUserAsync();
        if (user == null)
        {
            TempData["ErrorMessage"] = "انتهت جلسة تسجيل الدخول، يرجى المحاولة مرة أخرى.";
            return RedirectToAction(nameof(Login));
        }

        if (await IsAccountSuspendedAsync(user))
        {
            TempData["ErrorMessage"] = "تم تجميد هذا الحساب من قِبل الإدارة ولا يمكن تسجيل الدخول حالياً.";
            return RedirectToAction(nameof(Login));
        }

        var result = await signInManager.TwoFactorSignInAsync("Email", model.Code, model.RememberMe, model.RememberBrowser);
        if (result.Succeeded)
        {
            TempData["SuccessMessage"] = $"تم تأكيد هويتك برمز الأمان بنجاح! مرحباً بك يا {user.FullName}";
            return await HandleRoleRedirectAsync(user, model.ReturnUrl);
        }

        if (result.IsLockedOut)
        {
            TempData["ErrorMessage"] = "تم إيقاف الحساب مؤقتاً بسبب محاولات تحقق خاطئة متكررة.";
            return RedirectToAction(nameof(Login));
        }

        ModelState.AddModelError(nameof(model.Code), "رمز التحقق غير صحيح أو انتهت صلاحيته.");
        return View(model);
    }

    // =========================================================================
    // 8. External Google OAuth 2.0 Login (تسجيل الدخول الحقيقي بحساب Google)
    // =========================================================================

    // زرار وبدء توجيه المستخدم لتسجيل الدخول بحساب Google الرسمي
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ExternalLogin(string provider = "Google", string? returnUrl = null)
    {
        if (!string.Equals(provider, "Google", StringComparison.OrdinalIgnoreCase))
        {
            TempData["ErrorMessage"] = "مزود المصادقة المطلوب غير مدعوم.";
            return RedirectToAction(nameof(Login));
        }

        var googleClientId = configuration["Authentication:Google:ClientId"];
        var googleClientSecret = configuration["Authentication:Google:ClientSecret"];

        if (string.IsNullOrWhiteSpace(googleClientId) ||
            string.IsNullOrWhiteSpace(googleClientSecret) ||
            googleClientId.Contains("YOUR_CLIENT_ID", StringComparison.OrdinalIgnoreCase) ||
            googleClientSecret.Contains("YOUR_CLIENT_SECRET", StringComparison.OrdinalIgnoreCase))
        {
            logger.LogWarning("Google OAuth login attempted while ClientId or ClientSecret is not configured.");
            TempData["ErrorMessage"] = "تسجيل الدخول عبر Google غير متاح حالياً لعدم تهيئة بيانات الربط (ClientId / ClientSecret) على الخادم.";
            return RedirectToAction(nameof(Login));
        }

        var redirectUri = Url.Action(nameof(GoogleCallback), "Account", values: null, protocol: Request.Scheme);
        if (string.IsNullOrWhiteSpace(redirectUri))
        {
            TempData["ErrorMessage"] = "تعذر تحديد رابط العودة لمصادقة Google.";
            return RedirectToAction(nameof(Login));
        }

        var stateNonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var safeReturnUrl = !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : string.Empty;
        var protector = dataProtectionProvider.CreateProtector("San3ty.GoogleOAuthState");
        var cookiePayload = protector.Protect(JsonSerializer.Serialize(new GoogleOAuthStatePayload(stateNonce, safeReturnUrl)));

        Response.Cookies.Append(GoogleStateCookieName, cookiePayload, new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Secure = Request.IsHttps,
            Expires = DateTimeOffset.UtcNow.AddMinutes(10)
        });

        var googleAuthUrl = $"https://accounts.google.com/o/oauth2/v2/auth" +
                            $"?client_id={Uri.EscapeDataString(googleClientId)}" +
                            $"&redirect_uri={Uri.EscapeDataString(redirectUri)}" +
                            $"&response_type=code" +
                            $"&scope=openid%20profile%20email" +
                            $"&state={Uri.EscapeDataString(stateNonce)}" +
                            $"&prompt=select_account";

        return Redirect(googleAuthUrl);
    }

    private sealed record GoogleOAuthStatePayload(string Nonce, string ReturnUrl);

    // Callback لاستقبال الرد من سيرفر Google الرسمي
    [HttpGet]
    public async Task<IActionResult> GoogleCallback(string? code, string? state, string? error)
    {
        Request.Cookies.TryGetValue(GoogleStateCookieName, out var protectedState);
        Response.Cookies.Delete(GoogleStateCookieName);

        if (!string.IsNullOrEmpty(error))
        {
            logger.LogInformation("Google OAuth returned error or cancellation: {Error}", error);
            TempData["ErrorMessage"] = string.Equals(error, "access_denied", StringComparison.OrdinalIgnoreCase)
                ? "تم إلغاء تسجيل الدخول عبر حساب Google."
                : "تعذر إتمام المصادقة عبر حساب Google.";
            return RedirectToAction(nameof(Login));
        }

        if (string.IsNullOrWhiteSpace(state) || string.IsNullOrWhiteSpace(protectedState))
        {
            logger.LogWarning("Google OAuth callback rejected due to missing state or state cookie.");
            TempData["ErrorMessage"] = "انتهت صلاحية طلب المصادقة أو تعذر التحقق من الأمان (Invalid OAuth State). يرجى المحاولة مرة أخرى.";
            return RedirectToAction(nameof(Login));
        }

        string? returnUrl = null;
        try
        {
            var protector = dataProtectionProvider.CreateProtector("San3ty.GoogleOAuthState");
            var payloadJson = protector.Unprotect(protectedState);
            var payload = JsonSerializer.Deserialize<GoogleOAuthStatePayload>(payloadJson);

            if (payload == null || !CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(payload.Nonce),
                Encoding.UTF8.GetBytes(state)))
            {
                logger.LogWarning("Google OAuth state mismatch.");
                TempData["ErrorMessage"] = "فشل التحقق الأمني من جلسة Google (State Mismatch).";
                return RedirectToAction(nameof(Login));
            }

            returnUrl = string.IsNullOrEmpty(payload.ReturnUrl) ? null : payload.ReturnUrl;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Google OAuth state cookie decryption failed.");
            TempData["ErrorMessage"] = "انتهت صلاحية جلسة التحقق من Google. يرجى المحاولة مرة أخرى.";
            return RedirectToAction(nameof(Login));
        }

        if (string.IsNullOrEmpty(code))
        {
            TempData["ErrorMessage"] = "لم يتم استلام رمز التحقق من Google.";
            return RedirectToAction(nameof(Login));
        }

        var googleClientId = configuration["Authentication:Google:ClientId"];
        var googleClientSecret = configuration["Authentication:Google:ClientSecret"];
        var redirectUri = Url.Action(nameof(GoogleCallback), "Account", values: null, protocol: Request.Scheme);

        if (string.IsNullOrWhiteSpace(googleClientId) || string.IsNullOrWhiteSpace(googleClientSecret) || string.IsNullOrWhiteSpace(redirectUri))
        {
            TempData["ErrorMessage"] = "إعدادات مصادقة Google غير مكتملة على الخادم.";
            return RedirectToAction(nameof(Login));
        }

        try
        {
            var client = httpClientFactory.CreateClient("GoogleOAuth");
            using var tokenRequest = new HttpRequestMessage(HttpMethod.Post, "https://oauth2.googleapis.com/token")
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["code"] = code,
                    ["client_id"] = googleClientId,
                    ["client_secret"] = googleClientSecret,
                    ["redirect_uri"] = redirectUri,
                    ["grant_type"] = "authorization_code"
                })
            };

            using var tokenResponse = await client.SendAsync(tokenRequest);
            if (!tokenResponse.IsSuccessStatusCode)
            {
                logger.LogWarning("Google token exchange failed with status {StatusCode}", tokenResponse.StatusCode);
                TempData["ErrorMessage"] = "فشل استبدال رمز Google بـ Access Token.";
                return RedirectToAction(nameof(Login));
            }

            var tokenJson = await tokenResponse.Content.ReadAsStringAsync();
            using var tokenDoc = JsonDocument.Parse(tokenJson);
            if (!tokenDoc.RootElement.TryGetProperty("access_token", out var accessTokenProp))
            {
                TempData["ErrorMessage"] = "استجابة Google لم تتضمن رمز الوصول (Access Token).";
                return RedirectToAction(nameof(Login));
            }
            var accessToken = accessTokenProp.GetString();
            if (string.IsNullOrWhiteSpace(accessToken))
            {
                TempData["ErrorMessage"] = "رمز الوصول المستلم من Google غير صالح.";
                return RedirectToAction(nameof(Login));
            }

            using var userinfoRequest = new HttpRequestMessage(HttpMethod.Get, "https://www.googleapis.com/oauth2/v3/userinfo");
            userinfoRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            using var userinfoResponse = await client.SendAsync(userinfoRequest);
            if (!userinfoResponse.IsSuccessStatusCode)
            {
                logger.LogWarning("Google userinfo call failed with status {StatusCode}", userinfoResponse.StatusCode);
                TempData["ErrorMessage"] = "فشل جلب بيانات الحساب من Google.";
                return RedirectToAction(nameof(Login));
            }

            var userinfoJson = await userinfoResponse.Content.ReadAsStringAsync();
            using var userInfoDoc = JsonDocument.Parse(userinfoJson);
            var root = userInfoDoc.RootElement;

            var googleSub = root.TryGetProperty("sub", out var subProp) ? subProp.GetString() : null;
            var email = root.TryGetProperty("email", out var emailProp) ? emailProp.GetString() : null;
            var emailVerified = root.TryGetProperty("email_verified", out var evProp) && evProp.ValueKind == JsonValueKind.True;
            var name = root.TryGetProperty("name", out var n) ? n.GetString() : null;
            var picture = root.TryGetProperty("picture", out var picProp) ? picProp.GetString() : null;

            if (string.IsNullOrWhiteSpace(googleSub) || string.IsNullOrWhiteSpace(email) || !emailVerified)
            {
                logger.LogWarning("Google OAuth rejected: missing sub/email or unverified email (verified={EmailVerified}).", emailVerified);
                TempData["ErrorMessage"] = "يشترط أن يكون البريد الإلكتروني في حساب Google مؤكداً (Verified) لإتمام تسجيل الدخول.";
                return RedirectToAction(nameof(Login));
            }

            return await SignInOrRegisterGoogleUserAsync(googleSub, email, name ?? email, picture, returnUrl);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected error during Google OAuth callback.");
            TempData["ErrorMessage"] = "حدث خطأ أثناء الاتصال بخوادم Google. يرجى المحاولة مرة أخرى.";
            return RedirectToAction(nameof(Login));
        }
    }

    private async Task<string> GenerateUniquePhoneNumberAsync()
    {
        while (true)
        {
            var randomDigits = RandomNumberGenerator.GetInt32(10000000, 99999999).ToString();
            var phone = $"010{randomDigits}";
            var existsInUsers = await context.Users.AnyAsync(u => u.PhoneNumber == phone);
            var existsInIdentity = await userManager.Users.AnyAsync(u => u.PhoneNumber == phone);
            if (!existsInUsers && !existsInIdentity)
            {
                return phone;
            }
        }
    }

    private async Task<IActionResult> SignInOrRegisterGoogleUserAsync(string googleSubjectId, string email, string name, string? pictureUrl, string? returnUrl)
    {
        var user = await userManager.FindByLoginAsync("Google", googleSubjectId)
                   ?? await userManager.FindByEmailAsync(email);

        if (user == null)
        {
            var existingCustomer = await context.Customers.FirstOrDefaultAsync(c => c.Email == email);
            var existingTech = await context.Technicians.FirstOrDefaultAsync(t => t.Email == email);
            var existingAdmin = await context.Admins.FirstOrDefaultAsync(a => a.Email == email);

            string userPhone;
            string userRole = IdentitySeeder.RoleClient;

            if (existingTech != null)
            {
                userRole = IdentitySeeder.RoleProvider;
                userPhone = existingTech.PhoneNumber;
            }
            else if (existingAdmin != null)
            {
                userRole = IdentitySeeder.RoleAdmin;
                userPhone = existingAdmin.PhoneNumber;
            }
            else if (existingCustomer != null)
            {
                userRole = IdentitySeeder.RoleClient;
                userPhone = existingCustomer.PhoneNumber;
            }
            else
            {
                userPhone = await GenerateUniquePhoneNumberAsync();
            }

            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = name,
                PhoneNumber = userPhone,
                Address = "القاهرة - حساب Google الموثق",
                UserType = userRole,
                EmailConfirmed = true,
                TechnicianId = existingTech?.Id,
                CustomerId = existingCustomer?.Id
            };

            // Passwordless creation for verified OAuth account (no hardcoded password)
            var createResult = await userManager.CreateAsync(user);
            if (!createResult.Succeeded)
            {
                TempData["ErrorMessage"] = $"تعذر إكمال التسجيل بحساب Google: {string.Join(", ", createResult.Errors.Select(e => e.Description))}";
                return RedirectToAction(nameof(Login));
            }

            if (!await roleManager.RoleExistsAsync(userRole))
            {
                await roleManager.CreateAsync(new IdentityRole(userRole));
            }
            await userManager.AddToRoleAsync(user, userRole);

            if (userRole == IdentitySeeder.RoleClient && existingCustomer == null)
            {
                var customer = new Customer
                {
                    FullName = name,
                    Email = email,
                    PhoneNumber = userPhone,
                    Governorate = "القاهرة",
                    District = "المعادي",
                    AddressDetails = "حساب مسجل عبر Google",
                    AccountStatus = AccountStatus.Active,
                    IsEmailVerified = true,
                    EmailVerifiedAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                };
                context.Customers.Add(customer);
                await context.SaveChangesAsync();

                user.CustomerId = customer.Id;
                await userManager.UpdateAsync(user);
            }
        }
        else
        {
            var dirty = false;
            if (!user.EmailConfirmed)
            {
                user.EmailConfirmed = true;
                dirty = true;
            }

            if (user.UserType == IdentitySeeder.RoleProvider && !user.TechnicianId.HasValue)
            {
                var tech = await context.Technicians.FirstOrDefaultAsync(t => t.Email == user.Email);
                if (tech != null)
                {
                    user.TechnicianId = tech.Id;
                    dirty = true;
                    if (string.IsNullOrWhiteSpace(tech.ProfilePhotoUrl) && !string.IsNullOrWhiteSpace(pictureUrl))
                    {
                        tech.ProfilePhotoUrl = pictureUrl;
                        await context.SaveChangesAsync();
                    }
                }
            }
            else if (user.UserType == IdentitySeeder.RoleClient && !user.CustomerId.HasValue)
            {
                var cust = await context.Customers.FirstOrDefaultAsync(c => c.Email == user.Email);
                if (cust != null)
                {
                    user.CustomerId = cust.Id;
                    dirty = true;
                }
            }

            if (dirty)
            {
                await userManager.UpdateAsync(user);
            }
        }

        // Link Google external login in AspNetUserLogins if not already linked
        var existingLogins = await userManager.GetLoginsAsync(user);
        if (!existingLogins.Any(l => l.LoginProvider == "Google" && l.ProviderKey == googleSubjectId))
        {
            await userManager.AddLoginAsync(user, new UserLoginInfo("Google", googleSubjectId, "Google"));
        }

        if (await IsAccountSuspendedAsync(user))
        {
            TempData["ErrorMessage"] = "تم تجميد هذا الحساب من قِبل الإدارة ولا يمكن تسجيل الدخول حالياً. يرجى التواصل مع الدعم الفني.";
            return RedirectToAction(nameof(Login));
        }

        await signInManager.SignInAsync(user, isPersistent: false);
        TempData["SuccessMessage"] = $"تم تسجيل الدخول بنجاح عبر حساب Google! مرحباً بك يا {user.FullName}";

        return await HandleRoleRedirectAsync(user, returnUrl);
    }

    // =========================================================================
    // Helper Methods
    // =========================================================================

    private async Task<bool> IsAccountSuspendedAsync(ApplicationUser identityUser)
    {
        if (await userManager.IsLockedOutAsync(identityUser))
        {
            return true;
        }

        var domainUser = await context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u =>
                (identityUser.CustomerId.HasValue && u.Id == identityUser.CustomerId.Value) ||
                (identityUser.TechnicianId.HasValue && u.Id == identityUser.TechnicianId.Value) ||
                (!string.IsNullOrEmpty(identityUser.Email) && u.Email == identityUser.Email));

        return domainUser?.AccountStatus == AccountStatus.Suspended;
    }

    private async Task<IActionResult> HandleRoleRedirectAsync(ApplicationUser user, string? returnUrl)
    {
        if (await userManager.IsInRoleAsync(user, IdentitySeeder.RoleAdmin))
        {
            return RedirectToAction("Dashboard", "Admin");
        }

        if (await userManager.IsInRoleAsync(user, IdentitySeeder.RoleProvider))
        {
            return RedirectToAction("Dashboard", "Technician");
        }

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) && returnUrl != "/" && !returnUrl.Contains("AccessDenied") && !returnUrl.StartsWith("/Technician", StringComparison.OrdinalIgnoreCase) && !returnUrl.StartsWith("/Admin", StringComparison.OrdinalIgnoreCase))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Customer");
    }

    private IActionResult RedirectToDefaultDashboard()
    {
        if (User.IsInRole(IdentitySeeder.RoleAdmin))
        {
            return RedirectToAction("Dashboard", "Admin");
        }
        if (User.IsInRole(IdentitySeeder.RoleProvider))
        {
            return RedirectToAction("Dashboard", "Technician");
        }
        return RedirectToAction("Index", "Customer");
    }
}
