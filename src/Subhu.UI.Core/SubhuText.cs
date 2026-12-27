using System.Globalization;
using System.Resources;

namespace Subhu.UI;

/// <summary>Identifies a piece of text that a control shows or announces.</summary>
public enum SubhuTextKey
{
#pragma warning disable CS1591 // Each name states the English text it stands for.
    Ok,
    Cancel,
    Yes,
    No,
    Close,
    Required,
    NoMatches,
    MoreMatches,
    ShowList,
    ShowCalendar,
    MoreActions,
    Increase,
    Decrease,
    InvalidNumber,
    InvalidDate,
    InvalidTime,
    InvalidInput,
    IncompleteInput,
    OutOfRange,
    Info,
    Success,
    Warning,
    Error,
    Notifications,
    Busy,
    PasswordShown,
    PasswordHidden,
    Search,
    SearchFailed,
    ChooseFromList,
    Filter,
    InvalidFilter,
    NewLine,
    LineError,
    DeleteLine,
    DeleteLineQuestion,
    Totals,
    TotalCount,
    TotalAverage,
    TotalMinimum,
    TotalMaximum,
#pragma warning restore CS1591
}

/// <summary>
/// The localized text used inside controls. Text comes from <see cref="Provider"/> first, then from the
/// package resources for the current UI culture, then from English.
/// </summary>
public static class SubhuText
{
    private static readonly ResourceManager Resources = new("Subhu.UI.Resources.SubhuText", typeof(SubhuText).Assembly);

    /// <summary>
    /// An optional source for translations. Return <see langword="null"/> to use the built-in text. Set it
    /// once at startup: it is shared by the whole process, so select the language from the culture argument.
    /// </summary>
    public static Func<SubhuTextKey, CultureInfo, string?>? Provider { get; set; }

    /// <summary>Returns a text in the current UI culture.</summary>
    /// <param name="key">The text to return.</param>
    public static string Get(SubhuTextKey key)
    {
        var culture = CultureInfo.CurrentUICulture;
        return Provider?.Invoke(key, culture)
            ?? Resources.GetString(key.ToString(), culture)
            ?? key.ToString();
    }

    /// <summary>Returns a text in the current UI culture with its placeholders filled.</summary>
    /// <param name="key">The text to return.</param>
    /// <param name="args">The values for the placeholders.</param>
    public static string Format(SubhuTextKey key, params object?[] args) =>
        string.Format(CultureInfo.CurrentCulture, Get(key), args);

    /// <summary>Returns the localized name of a severity.</summary>
    /// <param name="severity">The severity to name.</param>
    public static string ForSeverity(SubhuSeverity severity) => Get(severity switch
    {
        SubhuSeverity.Success => SubhuTextKey.Success,
        SubhuSeverity.Warning => SubhuTextKey.Warning,
        SubhuSeverity.Error => SubhuTextKey.Error,
        _ => SubhuTextKey.Info,
    });
}
