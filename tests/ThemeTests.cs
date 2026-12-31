using HuskyNZ.V13.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Routing;

namespace HuskyNZ.V13.Tests;

public static class ThemeTests
{
    private const string Shared = "/Views/Shared/{0}.cshtml";
    private const string OldShared = "/Views/Old/Shared/{0}.cshtml";

    public static void StandardIsTheDefault()
    {
        Check.Equal(Shared, Locations(null));
        Check.Equal(Shared, Locations("theme=standard"));
        Check.Equal(Shared, Locations("theme=../../secret"));
    }

    public static void OldThemeLooksInItsOwnFolderFirst() =>
        Check.Equal($"{OldShared} {Shared}", Locations("theme=old"));

    private static string Locations(string? cookie)
    {
        var http = new DefaultHttpContext();
        http.Request.Headers.Cookie = cookie;
        var context = new ViewLocationExpanderContext(
            new ActionContext(http, new RouteData(), new ActionDescriptor()), "_Layout", "Home", null, null, false)
        {
            Values = new Dictionary<string, string?>(),
        };
        var theme = new SiteTheme();
        theme.PopulateValues(context);
        return string.Join(' ', theme.ExpandViewLocations(context, [Shared]));
    }
}
