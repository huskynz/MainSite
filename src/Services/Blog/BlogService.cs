using System.Globalization;
using HuskyNZ.V13.Models;
using HuskyNZ.V13.Text;

namespace HuskyNZ.V13.Services;

/// <summary>
/// Reads the posts in Content/Blog. Posts ship with the site, so they are read once.
/// In Development they are read on every request and drafts are included.
/// </summary>
public class BlogService
{
    private const int WordsPerMinute = 220;

    private readonly string _folder;
    private readonly bool _isDevelopment;
    private readonly ILogger<BlogService> _logger;
    private readonly Lazy<IReadOnlyList<BlogPost>> _published;

    public BlogService(IWebHostEnvironment environment, ILogger<BlogService> logger)
    {
        _folder = Path.Combine(environment.ContentRootPath, "Content", "Blog");
        _isDevelopment = environment.IsDevelopment();
        _logger = logger;
        _published = new(() => LoadPosts().Where(post => !post.Draft).ToList());
    }

    /// <summary>Newest first.</summary>
    public IReadOnlyList<BlogPost> GetPosts() => _isDevelopment ? LoadPosts() : _published.Value;

    // Looks the name up in the list instead of building a path from it, so an address
    // can never reach a file outside the blog folder.
    public BlogPostPage? GetPage(string slug)
    {
        var posts = GetPosts();
        for (var i = 0; i < posts.Count; i++)
        {
            if (posts[i].Slug.Equals(slug, StringComparison.OrdinalIgnoreCase))
            {
                return new BlogPostPage(posts[i], posts.ElementAtOrDefault(i - 1), posts.ElementAtOrDefault(i + 1));
            }
        }

        return null;
    }

    private List<BlogPost> LoadPosts()
    {
        if (!Directory.Exists(_folder))
        {
            return [];
        }

        var posts = new List<BlogPost>();
        foreach (var path in Directory.EnumerateFiles(_folder, "*.md"))
        {
            try
            {
                posts.Add(ReadPost(Path.GetFileNameWithoutExtension(path), File.ReadAllText(path)));
            }
            catch (Exception ex) when (ex is FormatException or IOException or UnauthorizedAccessException)
            {
                // One bad post must not take the whole blog down.
                _logger.LogError(ex, "Skipped blog post {File}.", Path.GetFileName(path));
            }
        }

        return posts.OrderByDescending(post => post.Date).ThenBy(post => post.Slug, StringComparer.Ordinal).ToList();
    }

    public static BlogPost ReadPost(string slug, string source)
    {
        var settings = FrontMatter.Parse(source);

        // One format only: 03-07-26 could be March or July.
        if (!DateOnly.TryParseExact(settings.GetText("date"), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            throw new FormatException($"The date must look like 2026-12-31, not '{settings.GetText("date")}'.");
        }

        var title = settings.GetText("title");
        if (title.Length == 0)
        {
            throw new FormatException("The post has no title.");
        }

        var words = settings.Body.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
        var content = Markdown.Render(settings.Body);
        return new BlogPost(slug, title, settings.GetText("summary"), date, settings.GetList("tags"), settings.GetFlag("draft"),
            content.Html, content.Headings, Math.Max(1, (int)Math.Round((double)words / WordsPerMinute)));
    }
}
