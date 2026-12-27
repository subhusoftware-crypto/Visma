using System.Globalization;

namespace Subhu.UI.WinForms;

/// <summary>Reads filters such as <c>&gt;100</c>, <c>&lt;=5</c> and <c>10..20</c>.</summary>
internal static class GridFilter
{
    public delegate bool Parser<T>(string text, out T value);

    // The longer signs first.
    private static readonly string[] Signs = [">=", "<=", "<>", ">", "<", "="];

    /// <summary>Returns the condition, or <see langword="null"/> when the text cannot be read.</summary>
    public static Func<T?, bool>? Parse<T>(string text, Parser<T> parse)
        where T : struct, IComparable<T>
    {
        text = text.Trim();
        if (text.IndexOf("..", StringComparison.Ordinal) is >= 0 and var dots)
        {
            var (from, to) = (text[..dots].Trim(), text[(dots + 2)..].Trim());
            T low = default;
            T high = default;
            if ((from.Length == 0 && to.Length == 0) || (from.Length > 0 && !parse(from, out low)) || (to.Length > 0 && !parse(to, out high)))
            {
                return null;
            }

            return value => value is { } given
                && (from.Length == 0 || given.CompareTo(low) >= 0) && (to.Length == 0 || given.CompareTo(high) <= 0);
        }

        var sign = Array.Find(Signs, candidate => text.StartsWith(candidate, StringComparison.Ordinal)) ?? string.Empty;
        if (!parse(text[sign.Length..].Trim(), out var limit))
        {
            return null;
        }

        return sign switch
        {
            ">=" => value => value is { } given && given.CompareTo(limit) >= 0,
            "<=" => value => value is { } given && given.CompareTo(limit) <= 0,
            ">" => value => value is { } given && given.CompareTo(limit) > 0,
            "<" => value => value is { } given && given.CompareTo(limit) < 0,
            "<>" => value => value is not { } given || given.CompareTo(limit) != 0,
            _ => value => value is { } given && given.CompareTo(limit) == 0,
        };
    }

    public static bool TryParseNumber(string text, out decimal value) =>
        decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out value);

    public static bool TryParseDate(string text, out DateTime value)
    {
        var isRead = DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.AllowWhiteSpaces, out value);
        value = value.Date;
        return isRead;
    }
}
