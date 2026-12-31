using Microsoft.AspNetCore.Mvc.Routing;

namespace HuskyNZ.V13.Controllers;

/// <summary>Address of a page. Like HttpGet, but also answers the HEAD requests that uptime monitors send.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class PageAttribute(string template) : HttpMethodAttribute(["GET", "HEAD"], template);
