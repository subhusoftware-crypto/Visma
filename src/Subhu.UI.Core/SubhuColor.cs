using System.Globalization;

namespace Subhu.UI;

/// <summary>An opaque sRGB color that does not depend on a UI framework.</summary>
/// <param name="R">The red channel.</param>
/// <param name="G">The green channel.</param>
/// <param name="B">The blue channel.</param>
public readonly record struct SubhuColor(byte R, byte G, byte B)
{
    /// <summary>Parses a color written as <c>#RRGGBB</c>.</summary>
    /// <param name="hex">The color text, including the leading <c>#</c>.</param>
    /// <exception cref="FormatException"><paramref name="hex"/> is not in the expected form.</exception>
    public static SubhuColor Parse(string hex)
    {
        ArgumentNullException.ThrowIfNull(hex);

        if (hex.Length != 7 || hex[0] != '#' ||
            !int.TryParse(hex.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var rgb))
        {
            throw new FormatException($"'{hex}' is not a color in the form #RRGGBB.");
        }

        return new SubhuColor((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
    }

    /// <summary>
    /// Returns the WCAG contrast ratio against another color, from 1 (identical) to 21 (black on white).
    /// </summary>
    /// <param name="other">The color to compare with.</param>
    public double ContrastWith(SubhuColor other)
    {
        var first = RelativeLuminance();
        var second = other.RelativeLuminance();
        return (Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05);
    }

    /// <summary>Returns the color as <c>#RRGGBB</c>.</summary>
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"#{R:X2}{G:X2}{B:X2}");

    private double RelativeLuminance() => 0.2126 * Linear(R) + 0.7152 * Linear(G) + 0.0722 * Linear(B);

    private static double Linear(byte channel)
    {
        var value = channel / 255d;
        return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }
}
