using System.Text;

namespace Subhu.UI;

/// <summary>
/// The colors used by every Subhu control. Start from <see cref="Light"/> or <see cref="Dark"/> and
/// change individual colors with a <c>with</c> expression.
/// </summary>
public sealed record SubhuPalette
{
    /// <summary>The built-in light palette.</summary>
    public static SubhuPalette Light { get; } = new();

    /// <summary>The built-in dark palette.</summary>
    public static SubhuPalette Dark { get; } = new()
    {
        IsDark = true,
        Background = SubhuColor.Parse("#10181B"),
        Surface = SubhuColor.Parse("#182327"),
        Text = SubhuColor.Parse("#E6EEF0"),
        TextMuted = SubhuColor.Parse("#A3B3B9"),
        Border = SubhuColor.Parse("#2E3E44"),
        BorderStrong = SubhuColor.Parse("#72868E"),
        Accent = SubhuColor.Parse("#5CC4D4"),
        AccentHover = SubhuColor.Parse("#82D4E1"),
        AccentSubtle = SubhuColor.Parse("#1F4249"),
        OnAccent = SubhuColor.Parse("#0B1A1D"),
        DisabledSurface = SubhuColor.Parse("#202C31"),
        DisabledText = SubhuColor.Parse("#7D8F96"),
        Info = SubhuColor.Parse("#8CBEF5"),
        Success = SubhuColor.Parse("#6FD39B"),
        Warning = SubhuColor.Parse("#F0BE5C"),
        Error = SubhuColor.Parse("#FF9A8F"),
    };

    /// <summary>Whether the palette is dark. Native parts, such as browser date pickers, follow this value.</summary>
    public bool IsDark { get; init; }

    /// <summary>The page or window background.</summary>
    public SubhuColor Background { get; init; } = SubhuColor.Parse("#F5F7F8");

    /// <summary>The background of editors, lists, dialogs and other raised areas.</summary>
    public SubhuColor Surface { get; init; } = SubhuColor.Parse("#FFFFFF");

    /// <summary>The main text color.</summary>
    public SubhuColor Text { get; init; } = SubhuColor.Parse("#17252B");

    /// <summary>The color of help text and placeholders.</summary>
    public SubhuColor TextMuted { get; init; } = SubhuColor.Parse("#52636B");

    /// <summary>The color of decorative separators.</summary>
    public SubhuColor Border { get; init; } = SubhuColor.Parse("#D3DCE0");

    /// <summary>The outline of interactive controls. Keep at least 3:1 contrast with <see cref="Surface"/>.</summary>
    public SubhuColor BorderStrong { get; init; } = SubhuColor.Parse("#76878F");

    /// <summary>The color of primary actions, checked states and focus indicators.</summary>
    public SubhuColor Accent { get; init; } = SubhuColor.Parse("#0F6B7A");

    /// <summary>The accent color while the pointer is over a control.</summary>
    public SubhuColor AccentHover { get; init; } = SubhuColor.Parse("#0B5461");

    /// <summary>The background of selected and highlighted items.</summary>
    public SubhuColor AccentSubtle { get; init; } = SubhuColor.Parse("#DCEFF2");

    /// <summary>The text color on <see cref="Accent"/> and on the four severity colors.</summary>
    public SubhuColor OnAccent { get; init; } = SubhuColor.Parse("#FFFFFF");

    /// <summary>The background of disabled controls.</summary>
    public SubhuColor DisabledSurface { get; init; } = SubhuColor.Parse("#EBEFF1");

    /// <summary>The text color of disabled controls.</summary>
    public SubhuColor DisabledText { get; init; } = SubhuColor.Parse("#7A8990");

    /// <summary>The color for <see cref="SubhuSeverity.Info"/>.</summary>
    public SubhuColor Info { get; init; } = SubhuColor.Parse("#1F66B5");

    /// <summary>The color for <see cref="SubhuSeverity.Success"/>.</summary>
    public SubhuColor Success { get; init; } = SubhuColor.Parse("#1E7B4A");

    /// <summary>The color for <see cref="SubhuSeverity.Warning"/>.</summary>
    public SubhuColor Warning { get; init; } = SubhuColor.Parse("#8A5A00");

    /// <summary>The color for <see cref="SubhuSeverity.Error"/>, invalid editors and destructive actions.</summary>
    public SubhuColor Error { get; init; } = SubhuColor.Parse("#B3261E");

    /// <summary>Returns the color for a severity.</summary>
    /// <param name="severity">The severity to look up.</param>
    public SubhuColor ForSeverity(SubhuSeverity severity) => severity switch
    {
        SubhuSeverity.Success => Success,
        SubhuSeverity.Warning => Warning,
        SubhuSeverity.Error => Error,
        _ => Info,
    };

    /// <summary>Returns the palette as CSS custom property declarations, each ending in a semicolon.</summary>
    public string ToCssVariables()
    {
        var css = new StringBuilder();
        css.Append("color-scheme:").Append(IsDark ? "dark" : "light").Append(';');
        Add("background", Background);
        Add("surface", Surface);
        Add("text", Text);
        Add("text-muted", TextMuted);
        Add("border", Border);
        Add("border-strong", BorderStrong);
        Add("accent", Accent);
        Add("accent-hover", AccentHover);
        Add("accent-subtle", AccentSubtle);
        Add("on-accent", OnAccent);
        Add("disabled-surface", DisabledSurface);
        Add("disabled-text", DisabledText);
        Add("info", Info);
        Add("success", Success);
        Add("warning", Warning);
        Add("error", Error);
        return css.ToString();

        void Add(string name, SubhuColor color) => css.Append("--vui-").Append(name).Append(':').Append(color).Append(';');
    }
}
