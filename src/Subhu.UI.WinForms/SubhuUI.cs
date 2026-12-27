using System.Runtime.CompilerServices;

namespace Subhu.UI.WinForms;

/// <summary>Sets up the controls for the whole application.</summary>
public static class SubhuUI
{
    private static readonly ConditionalWeakTable<Control, object> NavigationChoices = [];
    private static SubhuUiOptions _options = new();

    /// <summary>
    /// Whether <see cref="Initialize"/> was called. It is <see langword="false"/> in the Visual Studio designer. Until then, Enter
    /// presses the default button of the form, and the editor with the focus is not tinted.
    /// </summary>
    public static bool IsInitialized { get; private set; }

    /// <summary>A copy of the active settings. Changing the copy has no effect.</summary>
    public static SubhuUiOptions Options => IsInitialized
        ? _options with { Palette = SubhuTheme.Palette, Density = SubhuTheme.Density }
        : _options with { };

    internal static bool TintsFocus => IsInitialized && _options.EnableFocusAppearance;

    /// <summary>
    /// Applies the colors, density, font and keyboard behavior, also to standard menus, toolbars and status bars.
    /// Call it on the UI thread before the first form is created.
    /// Do not read <see cref="Control.DefaultFont"/> before it: Windows Forms then keeps the old font.
    /// A later call starts from the active settings, so it can change only the palette, and open forms follow.
    /// </summary>
    /// <param name="configure">Changes the settings. Without it, the defaults apply.</param>
    /// <exception cref="ArgumentException">A setting has a value that cannot be used. Nothing is changed.</exception>
    /// <exception cref="InvalidOperationException">
    /// The font changes after the first window was created, which Windows Forms does not allow. Nothing is changed.
    /// </exception>
    public static void Initialize(Action<SubhuUiOptions>? configure = null)
    {
        var options = Options;
        configure?.Invoke(options);
        Validate(options);

        if (!IsInitialized || options.FontFamily != _options.FontFamily || options.FontSize != _options.FontSize)
        {
            Application.SetDefaultFont(CreateFont(options));
        }

        // The caller may keep the object it configured.
        _options = options with { };
        IsInitialized = true;
        SubhuTheme.Apply(options.Palette, options.Density);

        // A new object, because setting it again repaints all menus and toolbars that are open.
        ToolStripManager.Renderer = new SubhuToolStripRenderer();
    }

    /// <summary>
    /// Turns the Enter navigation on or off for one control and everything in it, for example for a sign-in form where Enter
    /// must press the default button. The nearest control with a choice decides.
    /// </summary>
    /// <param name="control">A form, container or editor.</param>
    /// <param name="enabled">Whether Enter moves between the controls.</param>
    public static void SetKeyboardNavigation(Control control, bool enabled)
    {
        ArgumentNullException.ThrowIfNull(control);
        NavigationChoices.AddOrUpdate(control, enabled);
    }

    internal static bool MovesOnEnter(Control control)
    {
        if (!IsInitialized)
        {
            return false;
        }

        for (var current = control; current is not null; current = current.Parent)
        {
            if (NavigationChoices.TryGetValue(current, out var choice))
            {
                return (bool)choice;
            }
        }

        return _options.EnableKeyboardNavigation;
    }

    private static void Validate(SubhuUiOptions options)
    {
        if (options.Palette is null)
        {
            throw new ArgumentException("Choose a palette.", nameof(options));
        }

        if (!Enum.IsDefined(options.Density))
        {
            throw new ArgumentException($"Unknown density '{options.Density}'.", nameof(options));
        }

        if (string.IsNullOrWhiteSpace(options.FontFamily))
        {
            throw new ArgumentException("Enter a font family.", nameof(options));
        }

        if (options.FontSize is not (>= 6 and <= 36))
        {
            throw new ArgumentException("The font size must be between 6 and 36 points.", nameof(options));
        }
    }

    private static Font CreateFont(SubhuUiOptions options)
    {
        var font = new Font(options.FontFamily, options.FontSize);
        if (string.Equals(font.Name, options.FontFamily, StringComparison.OrdinalIgnoreCase))
        {
            return font;
        }

        // Windows replaced a missing font with its own choice.
        font.Dispose();
        return new Font("Segoe UI", options.FontSize);
    }
}
