using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;

namespace San3ty.Web.Controllers;

// كنترولر إدارة وتغيير لغات المنصة (العربية / الإنجليزية) وحفظ اختيار المستخدم في الكوكيز
public class LanguageController : Controller
{
    // زرار تبديل لغة الموقع بين العربية والإنجليزية
    [HttpPost]
    [HttpGet]
    public IActionResult SetLanguage(string culture, string returnUrl = "/")
    {
        // Normalize culture input
        if (culture != "ar-EG" && culture != "en-US" && culture != "ar" && culture != "en")
        {
            culture = "ar-EG";
        }

        Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
            new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddYears(1),
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                HttpOnly = false
            }
        );

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction("Dashboard", "Technician");
    }
}
