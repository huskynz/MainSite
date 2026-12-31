using HuskyNZ.V13.Text;

namespace HuskyNZ.V13.Models;

/// <param name="ReadingMinutes">An estimate, never less than one.</param>
public record BlogPost(
    string Slug,
    string Title,
    string Summary,
    DateOnly Date,
    IReadOnlyList<string> Tags,
    bool Draft,
    string HtmlContent,
    IReadOnlyList<MarkdownHeading> Headings,
    int ReadingMinutes);

/// <param name="Newer">The post published after this one, if any.</param>
/// <param name="Older">The post published before this one, if any.</param>
public record BlogPostPage(BlogPost Post, BlogPost? Newer, BlogPost? Older);
