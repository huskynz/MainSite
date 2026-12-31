using System.Diagnostics;
using HuskyNZ.V13.Models;
using Microsoft.AspNetCore.Mvc;

namespace HuskyNZ.V13.Controllers;

public class ErrorController : Controller
{
    // No verb: a failed POST is shown here as a POST.
    [Route("/error/{statusCode:int:range(400,599)}")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Index(int statusCode)
    {
        Response.StatusCode = statusCode;
        return View(ErrorPage.For(statusCode, Activity.Current?.Id ?? HttpContext.TraceIdentifier));
    }
}
