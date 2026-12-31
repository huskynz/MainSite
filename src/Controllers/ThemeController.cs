using HuskyNZ.V13.Services;
using Microsoft.AspNetCore.Mvc;

namespace HuskyNZ.V13.Controllers;

public class ThemeController : Controller
{
    /// <summary>Remembers the theme for a year and returns to the page the visitor was on.</summary>
    [HttpPost("/theme")]
    [RequestSizeLimit(8 * 1024)]
    public IActionResult Choose([FromForm] string? theme, [FromForm] string? from)
    {
        Response.Cookies.Append(SiteTheme.CookieName, theme == SiteTheme.Old ? SiteTheme.Old : SiteTheme.Standard, new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            MaxAge = TimeSpan.FromDays(365),
            SameSite = SameSiteMode.Lax,
            Secure = Request.IsHttps,
        });
        return LocalRedirect(Url.IsLocalUrl(from) ? from : "/");
    }
}
