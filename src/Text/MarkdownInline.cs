using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace HuskyNZ.V13.Text;

/// <summary>Turns the Markdown inside one block, such as links and emphasis, into HTML.</summary>
internal static partial class MarkdownInline
{
    private const string Escapable = "!\"#$%&'()*+,-./:;<=>?@[\\]^_`{|}~";

    /// <param name="insideLink">HTML does not allow a link inside a link.</param>
    public static string ToHtml(string text, bool insideLink = false)
    {
        var pieces = new List<Piece>();
        var plain = new StringBuilder();

        void Add(string html)
        {
            Flush();
            pieces.Add(new Piece { Html = html });
        }

        void Flush()
        {
            if (plain.Length > 0)
            {
                pieces.Add(new Piece { Html = Escape(plain.ToString()) });
                plain.Clear();
            }
        }

        var i = 0;
        while (i < text.Length)
        {
            var c = text[i];
            int end;
            string html;
            switch (c)
            {
                case '\\' when i + 1 < text.Length && text[i + 1] == '\n':
                    Add("<br>\n");
                    i += 2;
                    break;

                case '\\' when i + 1 < text.Length && Escapable.Contains(text[i + 1]):
                    plain.Append(text[i + 1]);
                    i += 2;
                    break;

                case '\n':
                    var spaces = plain.Length;
                    while (spaces > 0 && plain[spaces - 1] == ' ')
                    {
                        spaces--;
                    }

                    var isBreak = plain.Length - spaces >= 2;
                    plain.Length = spaces;
                    Add(isBreak ? "<br>\n" : "\n");
                    i++;
                    break;

                case '`':
                    var ticks = RunLength(text, i);
                    if (TryReadCode(text, i, ticks, out html, out end))
                    {
                        Add(html);
                        i = end;
                    }
                    else
                    {
                        plain.Append('`', ticks);
                        i += ticks;
                    }

                    break;

                case '!' when i + 1 < text.Length && text[i + 1] == '[' && TryReadLink(text, i + 1, out var alt, out var source, out var imageTitle, out end):
                    Add($"<img src=\"{Escape(SafeUrl(source))}\" alt=\"{Escape(ToPlainText(ToHtml(alt)))}\"{TitleAttribute(imageTitle)} loading=\"lazy\">");
                    i = end;
                    break;

                case '[' when !insideLink && TryReadLink(text, i, out var label, out var target, out var linkTitle, out end):
                    Add($"<a href=\"{Escape(SafeUrl(target))}\"{TitleAttribute(linkTitle)}>{ToHtml(label, insideLink: true)}</a>");
                    i = end;
                    break;

                case '<' when TryReadTag(text, i, insideLink, out html, out end):
                    Add(html);
                    i = end;
                    break;

                case '&' when EntityPattern().Match(text, i) is { Success: true } entity:
                    Add(entity.Value);
                    i += entity.Length;
                    break;

                case 'h' when !insideLink && (i == 0 || !char.IsLetterOrDigit(text[i - 1])) && BareUrlPattern().Match(text, i) is { Success: true } url:
                    var address = TrimUrl(url.Value);
                    Add($"<a href=\"{Escape(address)}\">{Escape(address)}</a>");
                    i += address.Length;
                    break;

                case '*' or '_' or '~':
                    Flush();
                    var run = RunLength(text, i);
                    pieces.Add(Piece.CreateDelimiter(text, i, run));
                    i += run;
                    break;

                default:
                    plain.Append(c);
                    i++;
                    break;
            }
        }

        Flush();
        MatchEmphasis(pieces);
        return string.Concat(pieces.Select(p => p.ToString())).Trim();
    }

    public static string ToPlainText(string html) => WebUtility.HtmlDecode(TagPattern().Replace(html, string.Empty));

    public static string Escape(string text) =>
        text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

    /// <summary>Allows web, email and relative addresses. Anything else, such as javascript:, becomes "#".</summary>
    private static string SafeUrl(string url)
    {
        // Browsers ignore control characters in an address, so they cannot be left to hide a scheme.
        url = string.Concat(WebUtility.HtmlDecode(url).Where(c => !char.IsControl(c))).Trim();
        var colon = url.IndexOf(':');
        var isRelative = colon < 0 || url.AsSpan(0, colon).IndexOfAny('/', '?', '#') >= 0;
        return isRelative || url[..colon].ToLowerInvariant() is "http" or "https" or "mailto" ? url : "#";
    }

    private static string TitleAttribute(string title) =>
        title.Length == 0 ? "" : $" title=\"{Escape(WebUtility.HtmlDecode(title))}\"";

    private static int RunLength(string text, int start)
    {
        var end = start;
        while (end < text.Length && text[end] == text[start])
        {
            end++;
        }

        return end - start;
    }

    private static bool TryReadCode(string text, int start, int ticks, out string html, out int end)
    {
        for (var i = start + ticks; i < text.Length; i++)
        {
            if (text[i] != '`')
            {
                continue;
            }

            var run = RunLength(text, i);
            if (run == ticks)
            {
                var code = text[(start + ticks)..i].Replace('\n', ' ');
                if (code.Length > 2 && code[0] == ' ' && code[^1] == ' ' && !string.IsNullOrWhiteSpace(code))
                {
                    code = code[1..^1];
                }

                html = $"<code>{Escape(code)}</code>";
                end = i + run;
                return true;
            }

            i += run - 1;
        }

        html = string.Empty;
        end = start;
        return false;
    }

    // Reads [label](target "title") with "start" at the opening bracket.
    private static bool TryReadLink(string text, int start, out string label, out string target, out string title, out int end)
    {
        label = target = title = string.Empty;
        end = start;

        var close = FindClosing(text, start, '[', ']');
        if (close < 0 || close + 1 >= text.Length || text[close + 1] != '(')
        {
            return false;
        }

        var match = LinkTargetPattern().Match(text, close + 1);
        if (!match.Success)
        {
            return false;
        }

        label = text[(start + 1)..close];
        target = Unescape(match.Groups["url"].Value);
        title = Unescape(match.Groups["title"].Value);
        end = match.Index + match.Length;
        return true;
    }

    private static int FindClosing(string text, int start, char open, char close)
    {
        var depth = 0;
        for (var i = start; i < text.Length; i++)
        {
            if (text[i] == '\\')
            {
                i++;
            }
            else if (text[i] == '`')
            {
                var ticks = RunLength(text, i);
                i = (TryReadCode(text, i, ticks, out _, out var end) ? end : i + ticks) - 1;
            }
            else if (text[i] == open)
            {
                depth++;
            }
            else if (text[i] == close && --depth == 0)
            {
                return i;
            }
        }

        return -1;
    }

    private static string Unescape(string text) => EscapePattern().Replace(text, "$1");

    private static bool TryReadTag(string text, int start, bool insideLink, out string html, out int end)
    {
        html = string.Empty;
        end = start;

        if (string.CompareOrdinal(text, start, "<!--", 0, 4) == 0)
        {
            var close = text.IndexOf("-->", start + 4, StringComparison.Ordinal);
            end = close + 3;
            return close >= 0;
        }

        if (AllowedTagPattern().Match(text, start) is { Success: true } tag)
        {
            html = tag.Groups["name"].Success ? $"<a id=\"{Escape(tag.Groups["name"].Value)}\"></a>" : "<br>";
            end = start + tag.Length;
            return true;
        }

        if (!insideLink && AutoLinkPattern().Match(text, start) is { Success: true } link)
        {
            var address = link.Groups["address"].Value;
            html = $"<a href=\"{(link.Groups["email"].Success ? "mailto:" : "")}{Escape(address)}\">{Escape(address)}</a>";
            end = start + link.Length;
            return true;
        }

        return false;
    }

    // Leaves out punctuation that belongs to the sentence, not the address.
    private static string TrimUrl(string url)
    {
        while (url.Length > 0 && (".,:;!?'\"*_~".Contains(url[^1])
            || url[^1] == ')' && url.Count(c => c == ')') > url.Count(c => c == '(')))
        {
            url = url[..^1];
        }

        return url;
    }

    // Pairs each closing run with the nearest opening run, following the CommonMark rules.
    private static void MatchEmphasis(List<Piece> pieces)
    {
        for (var closerIndex = 0; closerIndex < pieces.Count; closerIndex++)
        {
            var closer = pieces[closerIndex];
            while (closer.CanClose && closer.Remaining > 0)
            {
                var openerIndex = closerIndex - 1;
                while (openerIndex >= 0 && !pieces[openerIndex].CanPairWith(closer))
                {
                    openerIndex--;
                }

                if (openerIndex < 0)
                {
                    break;
                }

                var opener = pieces[openerIndex];
                var length = Math.Min(2, Math.Min(opener.Remaining, closer.Remaining));
                var tag = closer.Delimiter == '~' ? "del" : length == 2 ? "strong" : "em";
                opener.Remaining -= length;
                closer.Remaining -= length;
                opener.OpenTags = $"<{tag}>{opener.OpenTags}";
                closer.CloseTags += $"</{tag}>";

                for (var i = openerIndex + 1; i < closerIndex; i++)
                {
                    pieces[i].CanOpen = pieces[i].CanClose = false;
                }
            }
        }
    }

    private sealed class Piece
    {
        public string Html { get; init; } = "";
        public char Delimiter { get; private init; }
        public int Remaining { get; set; }
        public bool CanOpen { get; set; }
        public bool CanClose { get; set; }
        public string OpenTags { get; set; } = "";
        public string CloseTags { get; set; } = "";
        private int Length { get; init; }

        public static Piece CreateDelimiter(string text, int start, int length)
        {
            var delimiter = text[start];
            var before = start == 0 ? ' ' : text[start - 1];
            var after = start + length >= text.Length ? ' ' : text[start + length];
            var opens = !char.IsWhiteSpace(after) && (!IsPunctuation(after) || char.IsWhiteSpace(before) || IsPunctuation(before));
            var closes = !char.IsWhiteSpace(before) && (!IsPunctuation(before) || char.IsWhiteSpace(after) || IsPunctuation(after));

            return new Piece
            {
                Delimiter = delimiter,
                Length = length,
                Remaining = length,
                // An underscore inside a word, as in snake_case, is not emphasis.
                CanOpen = opens && (delimiter != '_' || !closes || IsPunctuation(before)) && (delimiter != '~' || length == 2),
                CanClose = closes && (delimiter != '_' || !opens || IsPunctuation(after)) && (delimiter != '~' || length == 2),
            };
        }

        public bool CanPairWith(Piece closer) =>
            CanOpen && Remaining > 0 && Delimiter == closer.Delimiter
            && !((CanClose || closer.CanOpen) && (Length + closer.Length) % 3 == 0 && (Length % 3 != 0 || closer.Length % 3 != 0));

        public override string ToString() => $"{Html}{CloseTags}{new string(Delimiter, Remaining)}{OpenTags}";

        private static bool IsPunctuation(char c) => char.IsPunctuation(c) || char.IsSymbol(c);
    }

    [GeneratedRegex(@"\G&(?:#[0-9]{1,7}|#[xX][0-9a-fA-F]{1,6}|[a-zA-Z][a-zA-Z0-9]{1,31});")]
    private static partial Regex EntityPattern();

    [GeneratedRegex(@"\Ghttps?://[^\s<]+")]
    private static partial Regex BareUrlPattern();

    // The address may hold one level of brackets, as Wikipedia addresses do.
    [GeneratedRegex("""\G\(\s*(?:<(?<url>[^<>\n]*)>|(?<url>(?:\\[^\s]|[^\s()\\<]|\((?:\\[^\s]|[^\s()\\])*\))*))(?:\s+(?:"(?<title>(?:\\.|[^"\\])*)"|'(?<title>(?:\\.|[^'\\])*)'))?\s*\)""")]
    private static partial Regex LinkTargetPattern();

    [GeneratedRegex(@"\\([!-/:-@\[-`{-~])")]
    private static partial Regex EscapePattern();

    [GeneratedRegex("""\G<(?:br\s*/?|a\s+(?:name|id)="(?<name>[^"<>]*)"\s*(?:/|>\s*</a))>""", RegexOptions.IgnoreCase)]
    private static partial Regex AllowedTagPattern();

    [GeneratedRegex(@"\G<(?<address>https?://[^\s<>]+|(?<email>[A-Za-z0-9.!#$%&'*+/=?^_`{|}~-]+@[A-Za-z0-9-]+(?:\.[A-Za-z0-9-]+)+))>")]
    private static partial Regex AutoLinkPattern();

    [GeneratedRegex("<[^>]*>")]
    private static partial Regex TagPattern();
}
