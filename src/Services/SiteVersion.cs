using System.Reflection;

namespace HuskyNZ.V13.Services;

public static class SiteVersion
{
    public static string Current { get; } = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "unknown";
}
