namespace HuskyNZ.V13.Models;

/// <summary>A page in the menu and in the header's drop-down list.</summary>
public record SitePage(string Name, string Address)
{
    public static readonly IReadOnlyList<SitePage> All =
    [
        new("Home", "/"),
        new("About Me", "/about"),
        new("Timeline", "/timeline"),
        new("Pressroom", "/press"),
        new("Contact", "/contact"),
    ];

    /// <summary>Whether a request is for this page or one below it, such as a blog post.</summary>
    public bool Contains(PathString path) =>
        Address == "/" ? path == "/" : path.StartsWithSegments(Address, StringComparison.OrdinalIgnoreCase);
}
