using System.Net;
using System.Text.RegularExpressions;

namespace Subhu.UI.WebChecks;

/// <summary>Reads the parts of a page that the checks need.</summary>
internal sealed partial class Page(string html)
{
    public string Html { get; } = html;

    /// <summary>The attributes of the element with an ID.</summary>
    public Dictionary<string, string> ById(string id) =>
        Elements().FirstOrDefault(item => item.Attributes.GetValueOrDefault("id") == id).Attributes
        ?? throw new InvalidOperationException($"The page has no element with the ID '{id}'.");

    public IEnumerable<(string Name, Dictionary<string, string> Attributes)> Elements() =>
        Tag().Matches(Html).Select(tag => (tag.Groups[1].Value, Attribute().Matches(tag.Groups[2].Value).ToDictionary(
            item => item.Groups[1].Value,
            item => WebUtility.HtmlDecode(item.Groups[2].Value),
            StringComparer.OrdinalIgnoreCase)));

    /// <summary>The visible text of the errors below an editor.</summary>
    public string Errors(string id)
    {
        var start = Html.IndexOf($"id=\"{id}-description\"", StringComparison.Ordinal);
        Check.That(start >= 0, $"The editor '{id}' has no description.");
        var end = Html.IndexOf("</div></div>", start, StringComparison.Ordinal);
        return WebUtility.HtmlDecode(AnyTag().Replace(Html[Html.IndexOf('>', start)..end], "")).Trim('>', ' ', '\n', '\r');
    }

    /// <summary>The fields that a browser posts from the first form when the user changes nothing.</summary>
    public List<KeyValuePair<string, string>> Fields()
    {
        var start = Html.IndexOf("<form", StringComparison.Ordinal);
        return new Page(Html[start..Html.IndexOf("</form>", start, StringComparison.Ordinal)]).AllFields();
    }

    private List<KeyValuePair<string, string>> AllFields()
    {
        var fields = new List<KeyValuePair<string, string>>();
        foreach (var (name, attributes) in Elements())
        {
            if (name == "input" && attributes.TryGetValue("name", out var key) && !attributes.ContainsKey("disabled") &&
                (attributes.GetValueOrDefault("type") is not ("checkbox" or "radio") || attributes.ContainsKey("checked")))
            {
                fields.Add(new(key, attributes.GetValueOrDefault("value", "")));
            }
        }

        foreach (Match select in Select().Matches(Html))
        {
            var chosen = Option().Matches(select.Groups[2].Value).Where(option => option.Value.Contains(" selected", StringComparison.Ordinal));
            fields.AddRange(chosen.Select(option => new KeyValuePair<string, string>(select.Groups[1].Value, WebUtility.HtmlDecode(option.Groups[1].Value))));
        }

        foreach (Match area in Area().Matches(Html))
        {
            fields.Add(new(area.Groups[1].Value, WebUtility.HtmlDecode(area.Groups[2].Value).TrimStart('\n')));
        }

        return fields;
    }

    [GeneratedRegex("""<([a-z][a-z0-9]*)((?:\s+[^\s=>/]+(?:="[^"]*")?)*)\s*/?>""")]
    private static partial Regex Tag();

    [GeneratedRegex("""\s([^\s=>/"]+)(?:="([^"]*)")?""")]
    private static partial Regex Attribute();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex AnyTag();

    [GeneratedRegex("""<select[^>]*\sname="([^"]*)"[^>]*>(.*?)</select>""", RegexOptions.Singleline)]
    private static partial Regex Select();

    [GeneratedRegex("""<option[^>]*\svalue="([^"]*)"[^>]*>""")]
    private static partial Regex Option();

    [GeneratedRegex("""<textarea[^>]*\sname="([^"]*)"[^>]*>(.*?)</textarea>""", RegexOptions.Singleline)]
    private static partial Regex Area();
}
