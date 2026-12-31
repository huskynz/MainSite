using System.Text.RegularExpressions;
using HuskyNZ.V13.Text;

namespace HuskyNZ.V13.Tests;

public static class MarkdownTests
{
    // Every heading ends with the same link, so the other tests leave it out.
    private static readonly Regex HeadingLink = new(" <a class=\"heading-link\".*?</a>");

    private static void Renders(string source, string expected) =>
        Check.Equal(expected, HeadingLink.Replace(Markdown.Render(source).Html, "").Replace("\n", ""));

    public static void Paragraphs() => Renders("One\ntwo\n\nThree", "<p>Onetwo</p><p>Three</p>");

    public static void LineBreaks() => Renders("One  \ntwo\\\nthree", "<p>One<br>two<br>three</p>");

    public static void HeadingsMoveBelowThePageTitle() =>
        Renders("# A b!\n## C ##\n# A b", "<h2 id=\"a-b\">A b!</h2><h3 id=\"c\">C</h3><h2 id=\"a-b-1\">A b</h2>");

    public static void HeadingsStayWhenThereIsNoTopLevel() => Renders("## A", "<h2 id=\"a\">A</h2>");

    public static void CommentsInCodeAreNotHeadings() =>
        Renders("## A\n```\n# no\n```", "<h2 id=\"a\">A</h2><div class=\"code\"><pre tabindex=\"0\"><code># no</code></pre></div>");

    public static void UnderlinedHeadings() => Renders("A\n---\n\n---", "<h2 id=\"a\">A</h2><hr>");

    public static void HashtagIsNotAHeading() => Renders("#tag", "<p>#tag</p>");

    public static void Emphasis()
    {
        Renders("*a* **b** ***c*** ~~d~~ _e_", "<p><em>a</em> <strong>b</strong> <em><strong>c</strong></em> <del>d</del> <em>e</em></p>");
        Renders("**a *b* c**", "<p><strong>a <em>b</em> c</strong></p>");
        Renders("*\"Why?\"* and", "<p><em>&quot;Why?&quot;</em> and</p>");
    }

    public static void NotEmphasis()
    {
        Renders("snake_case_name 2 * 3 * 4", "<p>snake_case_name 2 * 3 * 4</p>");
        Renders("**open and \\*literal\\* ~5", "<p>**open and *literal* ~5</p>");
    }

    public static void Code()
    {
        Renders("`a < *b*` ``c`d``", "<p><code>a &lt; *b*</code> <code>c`d</code></p>");
        Renders("```sh\n<b>\n\n  x\n```", "<div class=\"code\" data-language=\"sh\"><pre tabindex=\"0\"><code>&lt;b&gt;  x</code></pre></div>");
        Renders("    a\n    b", "<div class=\"code\"><pre tabindex=\"0\"><code>ab</code></pre></div>");
        Renders("```\nnever closed", "<div class=\"code\"><pre tabindex=\"0\"><code>never closed</code></pre></div>");
    }

    public static void Links()
    {
        Renders("[a *b*](/c \"T\")", "<p><a href=\"/c\" title=\"T\">a <em>b</em></a></p>");
        Renders("[w](https://x.nz/a_(b))", "<p><a href=\"https://x.nz/a_(b)\">w</a></p>");
        Renders("See https://x.nz/a_b_c. <me@x.nz>", "<p>See <a href=\"https://x.nz/a_b_c\">https://x.nz/a_b_c</a>. <a href=\"mailto:me@x.nz\">me@x.nz</a></p>");
        Renders("[not a link] (x)", "<p>[not a link] (x)</p>");
    }

    public static void Images()
    {
        Renders("![A \"b\"](/i.png)", "<figure><a href=\"/i.png\"><img src=\"/i.png\" alt=\"A &quot;b&quot;\" loading=\"lazy\"></a></figure>");
        Renders("[![i](/i.png)](/p)", "<p><a href=\"/p\"><img src=\"/i.png\" alt=\"i\" loading=\"lazy\"></a></p>");
    }

    public static void ImagesOnTheirOwnBecomeFigures()
    {
        Renders("![](/a.png \"One > two\")\n![b](/b.png)",
            "<figure><a href=\"/a.png\" aria-label=\"View image\"><img src=\"/a.png\" alt=\"\" title=\"One &gt; two\" loading=\"lazy\"></a><figcaption>One &gt; two</figcaption></figure>"
            + "<figure><a href=\"/b.png\"><img src=\"/b.png\" alt=\"b\" loading=\"lazy\"></a></figure>");
        Renders("Text ![b](/b.png)", "<p>Text <img src=\"/b.png\" alt=\"b\" loading=\"lazy\"></p>");
    }

    public static void HeadingsAreListed()
    {
        var page = Markdown.Render("## A & *b* <a name=\"X\"></a>\n### C");
        Check.Equal("2 a-b A & b;3 c C", string.Join(';', page.Headings.Select(h => $"{h.Level} {h.Id} {h.Text.Trim()}")));
        Check.Equal(true, page.Html.Contains("href=\"#a-b\""));
    }

    public static void UnsafeAddressesAreRemoved()
    {
        foreach (var url in new[] { "javascript:alert(1)", "JavaScript:x", "java&#115;cript:x", "data:text/html,x", "vbscript:x" })
        {
            Renders($"[a]({url})", "<p><a href=\"#\">a</a></p>");
        }

        Renders("[a](<java&#10;script:x>)", "<p><a href=\"#\">a</a></p>");
    }

    public static void OnlyAFewTagsAreAllowed()
    {
        Renders("a<br/>b <a name=\"X\"></a>", "<p>a<br>b <a id=\"X\"></a></p>");
        Renders("<script>x</script> <intro goes here>", "<p>&lt;script&gt;x&lt;/script&gt; &lt;intro goes here&gt;</p>");
        Renders("a <!-- hidden --> b\n\n<!-- also\n\nhidden -->\nc", "<p>a  b</p><p>c</p>");
    }

    public static void Entities() => Renders("&copy; AT&T &#x41;", "<p>&copy; AT&amp;T &#x41;</p>");

    public static void Lists()
    {
        Renders("- a\n- b\n  - c\n  - d\n- e", "<ul><li>a</li><li>b<ul><li>c</li><li>d</li></ul></li><li>e</li></ul>");
        Renders("3. a\n4. b", "<ol start=\"3\"><li>a</li><li>b</li></ol>");
        Renders("- a\n\n- b", "<ul><li><p>a</p></li><li><p>b</p></li></ul>");
        Renders("- a\nlazy\n\nafter", "<ul><li>alazy</li></ul><p>after</p>");
        Renders("Text\n- a", "<p>Text</p><ul><li>a</li></ul>");
        Renders("In\n2018. Then", "<p>In2018. Then</p>");
        Renders("- a\n* b", "<ul><li>a</li></ul><ul><li>b</li></ul>");
        Renders("1. a\n\n   ```\n   x\n   ```", "<ol><li><p>a</p><div class=\"code\"><pre tabindex=\"0\"><code>x</code></pre></div></li></ol>");
    }

    public static void Quotes() =>
        Renders("> a\n> - b\n\nc", "<blockquote><p>a</p><ul><li>b</li></ul></blockquote><p>c</p>");

    public static void Tables() =>
        Renders("| A | B |\n| --- | --: |\n| `x` | 1 |\n| a\\|b |\n\nc",
            "<div class=\"table-scroll\" tabindex=\"0\"><table><thead><tr><th>A</th><th class=\"align-right\">B</th></tr></thead>"
            + "<tbody><tr><td><code>x</code></td><td class=\"align-right\">1</td></tr>"
            + "<tr><td>a|b</td><td class=\"align-right\"></td></tr></tbody></table></div><p>c</p>");

    // Anything can be typed into a post. It must always finish, and never let a tag through.
    public static void SurvivesNonsense()
    {
        const string alphabet = "ab *_~`[]()!<>\\\n\n\t-+#|:1.&;\"'=";
        var random = new Random(13);
        for (var n = 0; n < 20_000; n++)
        {
            var source = string.Concat(Enumerable.Range(0, random.Next(1, 60)).Select(_ => alphabet[random.Next(alphabet.Length)]));
            if (Markdown.Render(source + "\n<script>").Html.Contains("<script"))
            {
                throw new Exception($"A tag got through: {source}");
            }
        }

        Markdown.Render(new string('>', 5_000) + new string('[', 5_000) + new string('*', 5_000));
        Markdown.Render(string.Concat(Enumerable.Range(0, 200).Select(n => new string(' ', n * 2) + "- a\n")));
    }
}
