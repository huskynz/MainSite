using HuskyNZ.V13.Models;
using HuskyNZ.V13.Services;
using Microsoft.AspNetCore.Mvc;

namespace HuskyNZ.V13.Controllers;

public class HomeController(TurnstileService turnstile) : Controller
{
    // The Standard Theme has the contact form on its home page.
    [Page("/")]
    public IActionResult Index() => View(ContactPage.Empty(turnstile.SiteKey));

    [Page("/about")]
    public IActionResult About() => View();

    /// <summary>Opens the page chosen in the header's drop-down list. Only listed pages work.</summary>
    [Page("/go")]
    public IActionResult Go(string? to) =>
        SitePage.All.FirstOrDefault(page => page.Address == to) is { } page ? LocalRedirect(page.Address) : NotFound();
}
