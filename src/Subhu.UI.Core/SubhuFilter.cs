using System.Globalization;
using System.Text;

namespace Subhu.UI;

/// <summary>How typed text is compared with list items.</summary>
public enum SubhuFilterMode
{
    /// <summary>The item contains the typed text.</summary>
    Contains,

    /// <summary>The item starts with the typed text.</summary>
    StartsWith,
}

/// <summary>The text matching used by combo boxes and autocomplete editors on both platforms.</summary>
public static class SubhuFilter
{
    /// <summary>
    /// Returns whether an item matches the typed text. Case is ignored, using the rules of the current culture,
    /// and so are the accents of Latin, Greek and Cyrillic text. The vowel signs of other scripts count, so a
    /// consonant finds the syllables that start with it. An empty query matches everything.
    /// </summary>
    /// <param name="item">The text of the list item.</param>
    /// <param name="query">The text the user typed.</param>
    /// <param name="mode">How to compare them.</param>
    public static bool IsMatch(string? item, string? query, SubhuFilterMode mode)
    {
        if (string.IsNullOrEmpty(query))
        {
            return true;
        }

        if (string.IsNullOrEmpty(item))
        {
            return false;
        }

        // Most lists hold plain text, which needs no conversion. Turkish and Azerbaijani have another small I.
        var culture = CultureInfo.CurrentCulture.TextInfo;
        if (Ascii.IsValid(item) && Ascii.IsValid(query) && culture.ToLower('I') == 'i')
        {
            return Matches(item, query, mode, StringComparison.OrdinalIgnoreCase);
        }

        return Matches(Fold(item, culture), Fold(query, culture), mode, StringComparison.Ordinal);
    }

    private static bool Matches(string item, string query, SubhuFilterMode mode, StringComparison comparison) =>
        mode == SubhuFilterMode.StartsWith ? item.StartsWith(query, comparison) : item.Contains(query, comparison);

    // isMatch in subhu-rules.js and in the Angular package follow the same steps.
    private static string Fold(string text, TextInfo culture)
    {
        if (!Ascii.IsValid(text))
        {
            text = WellFormed(text).Normalize(NormalizationForm.FormD);
            if (text.AsSpan().ContainsAnyInRange('\u0300', '\u036f'))
            {
                text = string.Concat(text.Where(character => character is < '\u0300' or > '\u036f'));
            }
        }

        // The small sigma at the end of a word is another character, but the same capital letter.
        return culture.ToLower(text).Replace('ς', 'σ');
    }

    // Normalize throws on half a surrogate pair, which a text box can hold while an emoji is typed, and on U+FFFE.
    private static string WellFormed(string text)
    {
        if (!text.AsSpan().ContainsAnyInRange('\ud800', '\udfff') && !text.Contains('\ufffe'))
        {
            return text;
        }

        var builder = new StringBuilder(text.Length);
        foreach (var rune in text.EnumerateRunes())
        {
            builder.Append(rune.Value == 0xfffe ? Rune.ReplacementChar : rune);
        }

        return builder.ToString();
    }
}
