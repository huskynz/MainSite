using Microsoft.AspNetCore.Mvc.Razor;

namespace HuskyNZ.V13.Services;

/// <summary>
/// The look a visitor has chosen, kept in a cookie. The Standard Theme is the default and its pages are in Views.
/// The Old Theme's pages are in Views/Old. Pages both share, such as the theme drop-down, are only in Views.
/// </summary>
public class SiteTheme : IViewLocationExpander
{
    public const string CookieName = "theme";
    public const string Old = "old";
    public const string Standard = "standard";

    public static string Current(HttpRequest request) => request.Cookies[CookieName] == Old ? Old : Standard;

    // The value is part of the key under which MVC remembers where it found a view.
    public void PopulateValues(ViewLocationExpanderContext context) =>
        context.Values[CookieName] = Current(context.ActionContext.HttpContext.Request);

    public IEnumerable<string> ExpandViewLocations(ViewLocationExpanderContext context, IEnumerable<string> viewLocations) =>
        context.Values[CookieName] == Old
            ? viewLocations.Select(location => location.Replace("/Views/", "/Views/Old/")).Concat(viewLocations)
            : viewLocations;
}
