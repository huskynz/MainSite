using System.Text;
using System.Text.RegularExpressions;

namespace HuskyNZ.V13.Text;

/// <param name="Id">Address of the heading on its page.</param>
public record MarkdownHeading(int Level, string Id, string Text);

/// <param name="Headings">In page order, for a list of contents.</param>
public record MarkdownDocument(string Html, IReadOnlyList<MarkdownHeading> Headings);

/// <summary>
/// Turns Markdown into HTML. Supported: headings, paragraphs, line breaks, lists, quotes,
/// code, tables, rules, images, links, emphasis and strikethrough. Raw HTML is shown as
/// text, except line breaks, comments and anchors, which posts use for their own indexes.
/// </summary>
public sealed partial class Markdown
{
    private const int MaxDepth = 16;

    private readonly StringBuilder _html = new();
    private readonly List<MarkdownHeading> _headings = [];
    private readonly HashSet<string> _headingIds = new(StringComparer.OrdinalIgnoreCase);
    private readonly int _headingShift;

    private Markdown(int headingShift) => _headingShift = headingShift;

    public static MarkdownDocument Render(string source)
    {
        var lines = source.ReplaceLineEndings("\n").Split('\n').Select(ExpandLeadingTabs).ToList();

        // The page already has an <h1> for the title, so a post that uses "#" moves down one level.
        var markdown = new Markdown(UsesTopLevelHeading(lines) ? 1 : 0);
        markdown.WriteBlocks(lines, tight: false, depth: 0);
        return new MarkdownDocument(markdown._html.ToString(), markdown._headings);
    }

    private static bool UsesTopLevelHeading(List<string> lines)
    {
        string? fence = null;
        for (var i = 0; i < lines.Count; i++)
        {
            if (fence is not null)
            {
                fence = IsClosingFence(lines[i], fence) ? null : fence;
            }
            else if (FencePattern().Match(lines[i]) is { Success: true } open)
            {
                fence = open.Groups["fence"].Value;
            }
            else if (HeadingPattern().Match(lines[i]) is { Success: true } heading && heading.Groups["level"].Length == 1
                || i > 0 && !IsBlank(lines[i - 1]) && SetextPattern().IsMatch(lines[i]) && lines[i].Contains('='))
            {
                return true;
            }
        }

        return false;
    }

    private void WriteBlocks(List<string> lines, bool tight, int depth)
    {
        var i = 0;
        while (i < lines.Count)
        {
            var line = lines[i];
            if (IsBlank(line))
            {
                i++;
            }
            else if (Indent(line) >= 4)
            {
                i = WriteIndentedCode(lines, i);
            }
            else if (FencePattern().Match(line) is { Success: true } fence)
            {
                i = WriteFencedCode(lines, i, fence);
            }
            else if (line.TrimStart().StartsWith("<!--", StringComparison.Ordinal))
            {
                while (i < lines.Count && !lines[i].Contains("-->"))
                {
                    i++;
                }

                i++;
            }
            else if (HeadingPattern().Match(line) is { Success: true } heading)
            {
                WriteHeading(heading.Groups["level"].Length, heading.Groups["text"].Value);
                i++;
            }
            else if (RulePattern().IsMatch(line))
            {
                _html.Append("<hr>\n");
                i++;
            }
            else if (depth < MaxDepth && QuotePattern().IsMatch(line))
            {
                i = WriteQuote(lines, i, depth);
            }
            else if (depth < MaxDepth && ListItemPattern().Match(line) is { Success: true } item)
            {
                i = WriteList(lines, i, item, depth);
            }
            else if (TryReadTableHeader(lines, i, out var header, out var alignments))
            {
                i = WriteTable(lines, i + 2, header, alignments);
            }
            else
            {
                i = WriteParagraph(lines, i, tight);
            }
        }
    }

    private void WriteHeading(int level, string text)
    {
        level = Math.Min(level + _headingShift, 6);
        var html = MarkdownInline.ToHtml(text.Trim());
var name = MarkdownInline.ToPlainText(html);
        var id = CreateHeadingId(name);
        _headings.Add(new MarkdownHeading(level, id, name));
        _html.Append($"<h{level} id=\"{id}\">{html} <a class=\"heading-link\" href=\"#{id}\" aria-label=\"Link to this section\">#</a></h{level}>\n");
    }

    private string CreateHeadingId(string text)
    {
        var id = new StringBuilder();
        foreach (var c in text.Trim().ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(c))
            {
                id.Append(c);
            }
            else if (id.Length > 0 && id[^1] != '-')
            {
                id.Append('-');
            }
        }

        var name = id.ToString().TrimEnd('-');
        name = name.Length == 0 ? "section" : name;
        var unique = name;
        for (var n = 1; !_headingIds.Add(unique); n++)
        {
            unique = $"{name}-{n}";
        }

        return unique;
    }

    private int WriteIndentedCode(List<string> lines, int i)
    {
        var code = new List<string>();
        while (i < lines.Count && (IsBlank(lines[i]) || Indent(lines[i]) >= 4))
        {
            code.Add(lines[i].Length > 4 ? lines[i][4..] : string.Empty);
            i++;
        }

        WriteCode(string.Join('\n', code).TrimEnd('\n', ' '), language: string.Empty);
        return i;
    }

    private int WriteFencedCode(List<string> lines, int i, Match open)
    {
        var fence = open.Groups["fence"].Value;
        var indent = Indent(lines[i]);
        var code = new List<string>();
        for (i++; i < lines.Count && !IsClosingFence(lines[i], fence); i++)
        {
            code.Add(lines[i][Math.Min(indent, Indent(lines[i]))..]);
        }

        WriteCode(string.Join('\n', code), open.Groups["info"].Value.Split(' ')[0]);
        return i + 1;
    }

    private void WriteCode(string code, string language)
    {
        // The style sheet shows the language as a label.
        var attribute = language.Length == 0 ? "" : $" data-language=\"{MarkdownInline.Escape(language)}\"";
        _html.Append($"<div class=\"code\"{attribute}><pre tabindex=\"0\"><code>{MarkdownInline.Escape(code)}\n</code></pre></div>\n");
    }

    private int WriteQuote(List<string> lines, int i, int depth)
    {
        var inner = new List<string>();
        for (; i < lines.Count && !IsBlank(lines[i]); i++)
        {
            var quote = QuotePattern().Match(lines[i]);
            if (!quote.Success && StartsBlock(lines[i]))
            {
                break;
            }

            inner.Add(quote.Success ? lines[i][quote.Length..] : lines[i]);
        }

        _html.Append("<blockquote>\n");
        WriteBlocks(inner, tight: false, depth + 1);
        _html.Append("</blockquote>\n");
        return i;
    }

    private int WriteList(List<string> lines, int i, Match first, int depth)
    {
        var kind = MarkerKind(first);
        var items = new List<List<string>>();
        var loose = false;
        var match = first;

        while (true)
        {
            // Text must reach this column to belong to the item.
            var gap = match.Groups["gap"].Length;
            var column = match.Length - gap + (gap is 0 or > 4 ? 1 : gap);
            var item = new List<string> { lines[i].Length > column ? lines[i][column..] : string.Empty };
            items.Add(item);

            for (i++; i < lines.Count; i++)
            {
                var line = lines[i];
                if (IsBlank(line))
                {
                    item.Add(string.Empty);
                }
                else if (Indent(line) >= column)
                {
                    item.Add(line[column..]);
                }
                else if (IsBlank(item[^1]) || StartsBlock(line) || ListItemPattern().IsMatch(line))
                {
                    break;
                }
                else
                {
                    item.Add(line.TrimStart());
                }
            }

            var trailing = item.Count;
            while (item.Count > 1 && IsBlank(item[^1]))
            {
                item.RemoveAt(item.Count - 1);
            }

            loose |= item.Skip(1).Any(IsBlank);
            if (i >= lines.Count || RulePattern().IsMatch(lines[i]))
            {
                break;
            }

            match = ListItemPattern().Match(lines[i]);
            if (!match.Success || MarkerKind(match) != kind)
            {
                break;
            }

            loose |= trailing != item.Count;
        }

        var ordered = kind is '.' or ')';
        var start = ordered ? int.Parse(first.Groups["marker"].Value[..^1]) : 1;
        _html.Append(!ordered ? "<ul>\n" : start == 1 ? "<ol>\n" : $"<ol start=\"{start}\">\n");
        foreach (var item in items)
        {
            _html.Append("<li>");
            WriteBlocks(item, tight: !loose, depth + 1);
            TrimEndOfOutput();
            _html.Append("</li>\n");
        }

        _html.Append(ordered ? "</ol>\n" : "</ul>\n");
        return i;
    }

    private static char MarkerKind(Match item) => item.Groups["marker"].Value[^1];

    private static bool TryReadTableHeader(List<string> lines, int i, out List<string> header, out List<string> alignments)
    {
        header = [];
        alignments = [];
        if (i + 1 >= lines.Count || !lines[i].Contains('|') || !TableDividerPattern().IsMatch(lines[i + 1]))
        {
            return false;
        }

        header = SplitRow(lines[i]);
        alignments = SplitRow(lines[i + 1])
            .Select(cell => (cell.StartsWith(':'), cell.EndsWith(':')) switch
            {
                (true, true) => "center",
                (false, true) => "right",
                _ => "",
            })
            .ToList();
        return header.Count == alignments.Count;
    }

    private int WriteTable(List<string> lines, int i, List<string> header, List<string> alignments)
    {
        _html.Append("<div class=\"table-scroll\" tabindex=\"0\"><table>\n<thead>\n");
        WriteRow("th", header, alignments);
        _html.Append("</thead>\n<tbody>\n");
        for (; i < lines.Count && !IsBlank(lines[i]) && !StartsBlock(lines[i]); i++)
        {
            WriteRow("td", SplitRow(lines[i]), alignments);
        }

        _html.Append("</tbody>\n</table></div>\n");
        return i;
    }

    private void WriteRow(string tag, List<string> cells, List<string> alignments)
    {
        _html.Append("<tr>");
        for (var c = 0; c < alignments.Count; c++)
        {
            // A class, because the site's content security policy blocks style attributes.
            var attribute = alignments[c].Length == 0 ? "" : $" class=\"align-{alignments[c]}\"";
            _html.Append($"<{tag}{attribute}>{(c < cells.Count ? MarkdownInline.ToHtml(cells[c]) : "")}</{tag}>");
        }

        _html.Append("</tr>\n");
    }

    private static List<string> SplitRow(string line)
    {
        var row = line.Trim();
        row = row.StartsWith('|') ? row[1..] : row;
        var cells = new List<string>();
        var cell = new StringBuilder();
        for (var i = 0; i < row.Length; i++)
        {
            if (row[i] == '\\' && i + 1 < row.Length && row[i + 1] == '|')
            {
                cell.Append('|');
                i++;
            }
            else if (row[i] == '|')
            {
                cells.Add(cell.ToString().Trim());
                cell.Clear();
            }
            else
            {
                cell.Append(row[i]);
            }
        }

        if (!IsBlank(cell.ToString()))
        {
            cells.Add(cell.ToString().Trim());
        }

        return cells;
    }

    private int WriteParagraph(List<string> lines, int i, bool tight)
    {
        var text = new List<string> { lines[i++].TrimStart() };
        while (i < lines.Count && !IsBlank(lines[i]))
        {
            if (SetextPattern().IsMatch(lines[i]))
            {
                WriteHeading(lines[i].Contains('=') ? 1 : 2, string.Join('\n', text));
                return i + 1;
            }

            if (StartsBlock(lines[i]) || TryReadTableHeader(lines, i, out _, out _))
            {
                break;
            }

            text.Add(lines[i++].TrimStart());
        }

        var html = MarkdownInline.ToHtml(string.Join('\n', text).TrimEnd());
        if (!tight && ImagesOnlyPattern().IsMatch(html))
        {
            foreach (Match image in ImagePattern().Matches(html))
            {
                WriteFigure(image);
            }
        }
        else if (html.Length > 0)
        {
            _html.Append(tight ? $"{html}\n" : $"<p>{html}</p>\n");
        }

        return i;
    }

    // An image on its own line opens at full size when clicked. Its title is the caption.
    private void WriteFigure(Match image)
    {
        var title = image.Groups["title"].Value;
        var label = image.Groups["alt"].Length == 0 ? " aria-label=\"View image\"" : "";
        var caption = title.Length == 0 ? "" : $"<figcaption>{title}</figcaption>";
        _html.Append($"<figure><a href=\"{image.Groups["src"].Value}\"{label}>{image.Value}</a>{caption}</figure>\n");
    }

    // Whether a line ends the paragraph above it.
    private static bool StartsBlock(string line) =>
        Indent(line) < 4
        && (FencePattern().IsMatch(line)
            || HeadingPattern().IsMatch(line)
            || RulePattern().IsMatch(line)
            || QuotePattern().IsMatch(line)
            || line.TrimStart().StartsWith("<!--", StringComparison.Ordinal)
            || ListItemPattern().Match(line) is { Success: true } item
                && item.Groups["gap"].Length > 0
                && (!char.IsAsciiDigit(item.Groups["marker"].Value[0]) || item.Groups["marker"].Value is "1." or "1)"));

    private static bool IsClosingFence(string line, string fence)
    {
        var trimmed = line.Trim();
        return Indent(line) < 4 && trimmed.Length >= fence.Length && trimmed.All(c => c == fence[0]);
    }

    private void TrimEndOfOutput()
    {
        while (_html.Length > 0 && _html[^1] == '\n')
        {
            _html.Length--;
        }
    }

    private static bool IsBlank(string line) => string.IsNullOrWhiteSpace(line);

    private static int Indent(string line) => line.Length - line.TrimStart(' ').Length;

    private static string ExpandLeadingTabs(string line)
    {
        var text = line.TrimStart(' ', '\t');
        var width = 0;
        foreach (var c in line[..^text.Length])
        {
            width += c == '\t' ? 4 - width % 4 : 1;
        }

        return new string(' ', width) + text;
    }

    [GeneratedRegex(@"^ {0,3}(?<fence>`{3,}(?=[^`]*$)|~{3,}) *(?<info>.*?) *$")]
    private static partial Regex FencePattern();

    [GeneratedRegex(@"^ {0,3}(?<level>#{1,6})(?: +(?<text>.*?))??(?: +#+)? *$")]
    private static partial Regex HeadingPattern();

    [GeneratedRegex(@"^ {0,3}([-*_])(?: *\1){2,} *$")]
    private static partial Regex RulePattern();

    [GeneratedRegex(@"^ {0,3}> ?")]
    private static partial Regex QuotePattern();

    [GeneratedRegex(@"^ {0,3}(?<marker>[-+*]|[0-9]{1,9}[.)])(?:(?<gap> +)(?=[^ ])|(?<gap>) *$)")]
    private static partial Regex ListItemPattern();

    [GeneratedRegex(@"^ {0,3}(?:=+|-+) *$")]
    private static partial Regex SetextPattern();

    [GeneratedRegex(@"^ {0,3}(?=.*\|)\|? *:?-+:? *(?:\| *:?-+:? *)*\|? *$")]
    private static partial Regex TableDividerPattern();

    // These two read our own output, where > and " inside a value are always escaped.
    [GeneratedRegex(@"^(?:<img [^>]*>(?:\s|<br>)*)+$")]
    private static partial Regex ImagesOnlyPattern();

    [GeneratedRegex("""<img src="(?<src>[^"]*)" alt="(?<alt>[^"]*)"(?: title="(?<title>[^"]*)")?[^>]*>""")]
    private static partial Regex ImagePattern();
}
