using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace San3ty.Web.Controllers;

public class HomeController(ILogger<HomeController> logger) : Controller
{
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        var requestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
        logger.LogError("Unhandled server exception rendered Error page. RequestId={RequestId}", requestId);
        ViewData["RequestId"] = requestId;
        return View();
    }
}
