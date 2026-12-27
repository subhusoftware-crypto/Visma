using DevExpress.LookAndFeel;
using DevExpress.Skins;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using Subhu.UI.WinForms.Appearance;

namespace Subhu.UI.WinForms;

/// <summary>Sets up the framework for the whole application.</summary>
public static class SubhuUI
{
    private static SubhuUiOptions _options = new();

    /// <summary>
    /// Whether <see cref="Initialize"/> was called. It is <see langword="false"/> in the Visual Studio designer, where the
    /// controls keep the DevExpress defaults.
    /// </summary>
    public static bool IsInitialized { get; private set; }

    /// <summary>A copy of the active settings. Changing the copy has no effect.</summary>
    public static SubhuUiOptions Options => _options with { };

    internal static SubhuUiOptions Active => _options;

    /// <summary>
    /// Applies the skin, density, font and editor behavior. Call it on the UI thread before the first form is created.
    /// A later call starts from the active settings, so it can change only the theme. Open forms follow the new theme,
    /// density and font.
    /// </summary>
    /// <param name="configure">Changes the settings. Without it, the defaults apply.</param>
    /// <exception cref="ArgumentException">A setting has a value that cannot be used. Nothing is changed.</exception>
    public static void Initialize(Action<SubhuUiOptions>? configure = null)
    {
        var options = Options;
        configure?.Invoke(options);
        Validate(options);

        // The caller may keep the object it configured.
        _options = options with { };
        IsInitialized = true;

        SkinManager.EnableFormSkins();
        SkinManager.EnableMdiFormSkins();
        ApplyFont(options);

        // Set the density here and not through a "compact" skin name: an unknown name silently selects another skin, and
        // the next skin change would drop the density.
        WindowsFormsSettings.CompactUIMode = options.Density == SubhuDensity.Compact ? DefaultBoolean.True : DefaultBoolean.False;
        UserLookAndFeel.Default.SetSkinStyle(AppearancePolicy.SkinName, AppearancePolicy.PaletteFor(options.Theme));
    }

    private static void Validate(SubhuUiOptions options)
    {
        if (!Enum.IsDefined(options.Theme))
        {
            throw new ArgumentException($"Unknown theme '{options.Theme}'.", nameof(options));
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

    private static void ApplyFont(SubhuUiOptions options)
    {
        var font = new Font(options.FontFamily, options.FontSize);
        if (!string.Equals(font.Name, options.FontFamily, StringComparison.OrdinalIgnoreCase))
        {
            // Windows replaced a missing font with its own choice.
            font.Dispose();
            font = new Font("Segoe UI", options.FontSize);
        }

        // The old fonts are not disposed: open controls can still use them.
        if (!font.Equals(WindowsFormsSettings.DefaultFont))
        {
            WindowsFormsSettings.DefaultFont = font;
            WindowsFormsSettings.DefaultMenuFont = font;
        }
    }
}
