using HuskyNZ.V13.Services;
using HuskyNZ.V13.Text;

namespace HuskyNZ.V13.Tests;

public static class BlogTests
{
    public static void ReadsSettings()
    {
        var post = BlogService.ReadPost("a", "---\r\ntitle: \"HuskyNZ's \\\"lab\\\": 2026\"\r\nsummary: 'It''s fine' \r\ndate: 2026-12-31\r\ndraft: true\r\ntags: [\"a, b\", c]\r\nother: x # note\r\n---\r\n\r\nHi");
        Check.Equal("HuskyNZ's \"lab\": 2026", post.Title);
        Check.Equal("It's fine", post.Summary);
        Check.Equal(new DateOnly(2026, 12, 31), post.Date);
        Check.Equal(true, post.Draft);
        Check.Equal("a, b;c", string.Join(';', post.Tags));
        Check.Equal("<p>Hi</p>\n", post.HtmlContent);
    }

    public static void ReadsListsOnSeparateLines() =>
        Check.Equal("a;b", string.Join(';', FrontMatter.Parse("---\ntags:\n  - a\n  - \"b\"\n---\n").GetList("tags")));

    public static void RulesInTheBodyAreNotSettings() =>
        Check.Equal("a\n\n---\n\nb", FrontMatter.Parse("---\ntitle: x\n---\na\n\n---\n\nb").Body);

    public static void RejectsUnclearPosts()
    {
        Check.Throws<FormatException>(() => BlogService.ReadPost("a", "No settings"));
        Check.Throws<FormatException>(() => BlogService.ReadPost("a", "---\ntitle: a\ndate: 03-07-26\n---\n"));
        Check.Throws<FormatException>(() => BlogService.ReadPost("a", "---\ndate: 2026-01-01\n---\n"));
        Check.Throws<FormatException>(() => BlogService.ReadPost("a", "---\ntitle: a\ndate: 2026-01-01\ndraft: ture\n---\n"));
        Check.Throws<FormatException>(() => BlogService.ReadPost("a", "---\ntitle: a"));
    }
}
