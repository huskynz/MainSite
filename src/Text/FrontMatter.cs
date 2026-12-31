namespace HuskyNZ.V13.Text;

/// <summary>
/// Reads the settings block at the top of a post. It covers the small part of YAML the
/// posts use: text, true/false, and lists written as [a, b] or as "- a" lines.
/// </summary>
public sealed class FrontMatter
{
    private readonly Dictionary<string, List<string>> _values;

    private FrontMatter(Dictionary<string, List<string>> values, string body)
    {
        _values = values;
        Body = body;
    }

    /// <summary>Everything after the settings block.</summary>
    public string Body { get; }

    public string GetText(string key) =>
        _values.TryGetValue(key, out var values) && values.Count > 0 ? values[0] : string.Empty;

    public IReadOnlyList<string> GetList(string key) =>
        _values.TryGetValue(key, out var values) ? values : [];

    /// <summary>Throws if the value is not true or false, so a typo cannot publish a draft.</summary>
    public bool GetFlag(string key)
    {
        var text = GetText(key);
        return text.Length != 0 && (bool.TryParse(text, out var flag)
            ? flag
            : throw new FormatException($"'{key}' must be true or false, not '{text}'."));
    }

    public static FrontMatter Parse(string source)
    {
        var text = source.TrimStart('\uFEFF').ReplaceLineEndings("\n").TrimStart('\n');
        var values = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        var lines = text.Split('\n');

        if (lines[0].TrimEnd() != "---")
        {
            return new FrontMatter(values, text);
        }

        var end = Array.FindIndex(lines, 1, line => line.TrimEnd() == "---");
        if (end < 0)
        {
            throw new FormatException("The settings block has no closing '---'.");
        }

        List<string>? current = null;
        foreach (var line in lines[1..end])
        {
            var trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed[0] == '#')
            {
                continue;
            }

            if (trimmed.StartsWith("- ", StringComparison.Ordinal) && current is not null)
            {
                current.Add(ReadScalar(trimmed[2..]));
                continue;
            }

            var colon = trimmed.IndexOf(':');
            if (colon <= 0)
            {
                throw new FormatException($"Expected 'name: value' but found '{trimmed}'.");
            }

            current = ReadValue(trimmed[(colon + 1)..].Trim());
            values[trimmed[..colon].Trim()] = current;
        }

        return new FrontMatter(values, string.Join('\n', lines[(end + 1)..]).TrimStart('\n'));
    }

    private static List<string> ReadValue(string value)
    {
        if (value.Length == 0)
        {
            return [];
        }

        return value.StartsWith('[') && value.EndsWith(']')
            ? SplitList(value[1..^1]).Select(ReadScalar).Where(v => v.Length > 0).ToList()
            : [ReadScalar(value)];
    }

    // Splits on commas that are not inside quotes.
    private static IEnumerable<string> SplitList(string value)
    {
        var start = 0;
        var quote = '\0';
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            if (quote != '\0')
            {
                if (c == '\\' && quote == '"')
                {
                    i++;
                }
                else if (c == quote)
                {
                    quote = '\0';
                }
            }
            else if (c is '"' or '\'' && string.IsNullOrWhiteSpace(value[start..i]))
            {
                quote = c;
            }
            else if (c == ',')
            {
                yield return value[start..i];
                start = i + 1;
            }
        }

        yield return value[start..];
    }

    private static string ReadScalar(string value)
    {
        value = value.Trim();
        if (value.Length >= 2 && value[0] == '"' && value[^1] == '"')
        {
            return value[1..^1].Replace("\\\"", "\"").Replace("\\\\", "\\");
        }

        if (value.Length >= 2 && value[0] == '\'' && value[^1] == '\'')
        {
            return value[1..^1].Replace("''", "'");
        }

        var comment = value.IndexOf(" #", StringComparison.Ordinal);
        return comment < 0 ? value : value[..comment].TrimEnd();
    }
}
