using System.Globalization;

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
    private const CompareOptions Options = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;

    /// <summary>
    /// Returns whether an item matches the typed text. Case and accents are ignored, using the rules of
    /// the current culture. An empty query matches everything.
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

        var compare = CultureInfo.CurrentCulture.CompareInfo;
        return mode == SubhuFilterMode.StartsWith
            ? compare.IsPrefix(item, query, Options)
            : compare.IndexOf(item, query, Options) >= 0;
    }
}
