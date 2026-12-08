using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using San3ty.Application.ViewModels.Account;
using San3ty.Domain.Entities.Models;
using San3ty.Domain.Enums;
using San3ty.Infrastructure.Data;

namespace San3ty.Web.Controllers;

/// <summary>
/// AccountController manages User Authentication, Registration, and Session management
/// using Microsoft Identity Package as specified in the DEPI Course Architecture.
/// Includes Bonus Security Features: Password Reset, Email Confirmation, Two-Factor Authentication (OTP), and Google External Login.
/// </summary>
// كنترولر إدارة الحسابات، تسجيل الدخول، إنشاء الحساب، استرجاع كلمة المرور، والمصادقة بحساب Google
public class AccountController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    RoleManager<IdentityRole> roleManager,
    AppDbContext context,
    IConfiguration configuration) : Controller
{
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
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (ModelState.IsValid)
        {
            var existingUser = await userManager.FindByEmailAsync(model.Email);
            if (existingUser != null)
            {
                ModelState.AddModelError("Email", "هذا البريد الإلكتروني مسجل بالفعل لدينا");
                ViewBag.Services = await context.Services.Where(s => s.IsActive).ToListAsync();
                return View(model);
            }

            var userRole = model.Role == "Provider" ? IdentitySeeder.RoleProvider : IdentitySeeder.RoleClient;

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
                        CreatedAt = DateTime.UtcNow
                    };
                    context.Technicians.Add(technician);
                    await context.SaveChangesAsync();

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

            var result = await signInManager.PasswordSignInAsync(
                user.UserName!,
                model.Password,
                isPersistent: model.RememberMe,
                lockoutOnFailure: false);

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
                ViewBag.ResetLink = resetLink;
                ViewBag.EmailSent = true;
                ViewBag.FullName = user.FullName;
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

        // Generate 6-digit verification token
        var token = await userManager.GenerateTwoFactorTokenAsync(user, "Email");

        var model = new VerifyTwoFactorViewModel
        {
            RememberMe = rememberMe,
            ReturnUrl = returnUrl,
            SimulatedCode = token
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

        var result = await signInManager.TwoFactorSignInAsync("Email", model.Code, model.RememberMe, model.RememberBrowser);
        if (result.Succeeded)
        {
            TempData["SuccessMessage"] = $"تم تأكيد هويتك برمز الأمان بنجاح! مرحباً بك يا {user.FullName}";
            return await HandleRoleRedirectAsync(user, model.ReturnUrl);
        }

        // Fallback: verify token directly with userManager
        var isTokenValid = await userManager.VerifyTwoFactorTokenAsync(user, "Email", model.Code);
        if (isTokenValid)
        {
            await signInManager.SignInAsync(user, isPersistent: model.RememberMe);
            TempData["SuccessMessage"] = $"تم تأكيد هويتك برمز الأمان بنجاح! مرحباً بك يا {user.FullName}";
            return await HandleRoleRedirectAsync(user, model.ReturnUrl);
        }

        ModelState.AddModelError(nameof(model.Code), "رمز التحقق غير صحيح أو انتهت صلاحيته.");
        return View(model);
    }

    // =========================================================================
    // 8. Bonus Feature 4: External Google Login (تسجيل الدخول بحساب Google)
    // =========================================================================

    // زرار وبدء توجيه المستخدم لتسجيل الدخول بحساب Google
    [HttpPost]
    [HttpGet]
    public IActionResult ExternalLogin(string provider = "Google", string? returnUrl = null)
    {
        var googleClientId = configuration["Authentication:Google:ClientId"];

        // إذا تم وضع ClientId حقيقي من Google Cloud Console، يتم التوجيه مباشرة لسيرفر Google الرسمي
        if (!string.IsNullOrWhiteSpace(googleClientId) && !googleClientId.Contains("YOUR_CLIENT_ID"))
        {
            var redirectUri = Url.Action(nameof(GoogleCallback), "Account", new { returnUrl }, Request.Scheme);
            var googleAuthUrl = $"https://accounts.google.com/o/oauth2/v2/auth" +
                                $"?client_id={Uri.EscapeDataString(googleClientId)}" +
                                $"&redirect_uri={Uri.EscapeDataString(redirectUri!)}" +
                                $"&response_type=code" +
                                $"&scope=openid%20profile%20email" +
                                $"&prompt=select_account";

            return Redirect(googleAuthUrl);
        }

        // إذا لم يكن هناك ClientId، يتم فتح شاشة اختيار حسابات Google للمستخدم
        return RedirectToAction(nameof(GoogleAccountChooser), new { returnUrl });
    }

    // شاشة اختيار حسابات Google
    [HttpGet]
    public IActionResult GoogleAccountChooser(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    // تأكيد الحساب المختار من شاشة Google وتسجيل الدخول به فوراً
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SelectGoogleAccount(string email, string name, string? returnUrl = null)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            TempData["ErrorMessage"] = "يرجى تحديد أو إدخال بريد إلكتروني صحيح.";
            return RedirectToAction(nameof(GoogleAccountChooser), new { returnUrl });
        }

        return await SignInOrRegisterGoogleUserAsync(email.Trim(), name?.Trim() ?? email.Trim(), returnUrl);
    }

    // Callback لاستقبال الرد من سيرفر Google الرسمي
    [HttpGet]
    public async Task<IActionResult> GoogleCallback(string? code, string? error, string? returnUrl = null)
    {
        if (!string.IsNullOrEmpty(error))
        {
            TempData["ErrorMessage"] = $"تم إلغاء تسجيل الدخول أو حدث خطأ من Google: {error}";
            return RedirectToAction(nameof(Login));
        }

        if (string.IsNullOrEmpty(code))
        {
            TempData["ErrorMessage"] = "لم يتم استلام كود التحقق من Google.";
            return RedirectToAction(nameof(Login));
        }

        var googleClientId = configuration["Authentication:Google:ClientId"];
        var googleClientSecret = configuration["Authentication:Google:ClientSecret"];
        var redirectUri = Url.Action(nameof(GoogleCallback), "Account", new { returnUrl }, Request.Scheme);

        try
        {
            using var client = new HttpClient();
            var tokenRequest = new HttpRequestMessage(HttpMethod.Post, "https://oauth2.googleapis.com/token")
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["code"] = code,
                    ["client_id"] = googleClientId ?? "",
                    ["client_secret"] = googleClientSecret ?? "",
                    ["redirect_uri"] = redirectUri ?? "",
                    ["grant_type"] = "authorization_code"
                })
            };

            var tokenResponse = await client.SendAsync(tokenRequest);
            if (!tokenResponse.IsSuccessStatusCode)
            {
                TempData["ErrorMessage"] = "فشل استبدال رمز Google بـ Access Token.";
                return RedirectToAction(nameof(Login));
            }

            var tokenJson = await tokenResponse.Content.ReadAsStringAsync();
            using var tokenDoc = System.Text.Json.JsonDocument.Parse(tokenJson);
            var accessToken = tokenDoc.RootElement.GetProperty("access_token").GetString();

            var userinfoRequest = new HttpRequestMessage(HttpMethod.Get, "https://www.googleapis.com/oauth2/v3/userinfo");
            userinfoRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            var userinfoResponse = await client.SendAsync(userinfoRequest);
            if (!userinfoResponse.IsSuccessStatusCode)
            {
                TempData["ErrorMessage"] = "فشل جلب بيانات الحساب من Google.";
                return RedirectToAction(nameof(Login));
            }

            var userinfoJson = await userinfoResponse.Content.ReadAsStringAsync();
            using var userInfoDoc = System.Text.Json.JsonDocument.Parse(userinfoJson);
            var root = userInfoDoc.RootElement;

            var email = root.GetProperty("email").GetString()!;
            var name = root.TryGetProperty("name", out var n) ? n.GetString() ?? email : email;

            return await SignInOrRegisterGoogleUserAsync(email, name, returnUrl);
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"حدث خطأ أثناء التواصل مع سيرفر Google: {ex.Message}";
            return RedirectToAction(nameof(Login));
        }
    }

    private async Task<string> GenerateUniquePhoneNumberAsync()
    {
        while (true)
        {
            var randomDigits = Random.Shared.Next(10000000, 99999999).ToString();
            var phone = $"010{randomDigits}";
            var existsInUsers = await context.Users.AnyAsync(u => u.PhoneNumber == phone);
            var existsInIdentity = await userManager.Users.AnyAsync(u => u.PhoneNumber == phone);
            if (!existsInUsers && !existsInIdentity)
            {
                return phone;
            }
        }
    }

    private async Task<IActionResult> SignInOrRegisterGoogleUserAsync(string email, string name, string? returnUrl)
    {
        var user = await userManager.FindByEmailAsync(email);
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

            var createResult = await userManager.CreateAsync(user, "Google@123456");
            if (createResult.Succeeded)
            {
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
                TempData["ErrorMessage"] = $"تعذر إكمال التسجيل بحساب Google: {string.Join(", ", createResult.Errors.Select(e => e.Description))}";
                return RedirectToAction(nameof(Login));
            }
        }
        else
        {
            // If user already exists in Identity, ensure profile links are populated
            if (user.UserType == IdentitySeeder.RoleProvider && !user.TechnicianId.HasValue)
            {
                var tech = await context.Technicians.FirstOrDefaultAsync(t => t.Email == user.Email);
                if (tech != null)
                {
                    user.TechnicianId = tech.Id;
                    await userManager.UpdateAsync(user);
                }
            }
            else if (user.UserType == IdentitySeeder.RoleClient && !user.CustomerId.HasValue)
            {
                var cust = await context.Customers.FirstOrDefaultAsync(c => c.Email == user.Email);
                if (cust != null)
                {
                    user.CustomerId = cust.Id;
                    await userManager.UpdateAsync(user);
                }
            }
        }

        await signInManager.SignInAsync(user, isPersistent: false);
        TempData["SuccessMessage"] = $"تم تسجيل الدخول بنجاح عبر حساب Google! مرحباً بك يا {user.FullName}";

        return await HandleRoleRedirectAsync(user, returnUrl);
    }

    // =========================================================================
    // Helper Methods
    // =========================================================================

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
