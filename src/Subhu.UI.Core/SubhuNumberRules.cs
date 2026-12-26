using System.Globalization;

namespace Subhu.UI;

/// <summary>The parsing, formatting, range and stepping rules shared by the numeric editors.</summary>
public sealed record SubhuNumberRules
{
    /// <summary>The largest supported value of <see cref="DecimalPlaces"/>.</summary>
    public const int MaxDecimalPlaces = 28;

    /// <summary>The smallest accepted value.</summary>
    public decimal Minimum { get; init; } = decimal.MinValue;

    /// <summary>The largest accepted value.</summary>
    public decimal Maximum { get; init; } = decimal.MaxValue;

    /// <summary>The amount added or removed by one step.</summary>
    public decimal Increment { get; init; } = 1m;

    /// <summary>The number of decimals kept and shown.</summary>
    public int DecimalPlaces { get; init; }

    /// <summary>Whether formatted values contain group separators.</summary>
    public bool ThousandsSeparator { get; init; }

    /// <summary>Rounds a value to <see cref="DecimalPlaces"/>. Halves round away from zero.</summary>
    /// <param name="value">The value to round.</param>
    public decimal Round(decimal value) => decimal.Round(value, DecimalPlaces, MidpointRounding.AwayFromZero);

    /// <summary>Returns whether a value lies between <see cref="Minimum"/> and <see cref="Maximum"/>.</summary>
    /// <param name="value">The value to check.</param>
    public bool IsInRange(decimal value) => value >= Minimum && value <= Maximum;

    /// <summary>
    /// Reads typed text. Empty text is valid and gives <see langword="null"/>. A value outside the range is
    /// rejected and never changed silently.
    /// </summary>
    /// <param name="text">The typed text.</param>
    /// <param name="culture">The culture whose separators apply.</param>
    /// <param name="value">The parsed and rounded value.</param>
    /// <param name="error">A localized message when the method returns <see langword="false"/>.</param>
    public bool TryParse(string? text, CultureInfo culture, out decimal? value, out string? error)
    {
        value = null;
        error = null;

        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        if (!decimal.TryParse(text, NumberStyles.Number, culture, out var parsed))
        {
            error = SubhuText.Get(SubhuTextKey.InvalidNumber);
            return false;
        }

        parsed = Round(parsed);
        if (!IsInRange(parsed))
        {
            error = SubhuText.Format(SubhuTextKey.OutOfRange, Describe(Minimum), Describe(Maximum));
            return false;
        }

        value = parsed;
        return true;

        string Describe(decimal limit) =>
            limit is decimal.MinValue or decimal.MaxValue ? "…" : Format(limit, culture);
    }

    /// <summary>Formats a value for display.</summary>
    /// <param name="value">The value, or <see langword="null"/> for empty text.</param>
    /// <param name="culture">The culture whose separators apply.</param>
    public string Format(decimal? value, CultureInfo culture) =>
        value?.ToString((ThousandsSeparator ? "N" : "F") + DecimalPlaces.ToString(CultureInfo.InvariantCulture), culture) ?? string.Empty;

    /// <summary>Returns the value one step up or down, kept inside the range.</summary>
    /// <param name="value">The current value. An empty editor steps from zero.</param>
    /// <param name="up"><see langword="true"/> to increase, <see langword="false"/> to decrease.</param>
    public decimal Step(decimal? value, bool up)
    {
        var current = Math.Clamp(value ?? 0m, Minimum, Maximum);

        // Compare the remaining distance first: adding to a value near decimal.MaxValue would overflow.
        if (up)
        {
            return current > Maximum - Increment ? Maximum : Round(current + Increment);
        }

        return current < Minimum + Increment ? Minimum : Round(current - Increment);
    }
}
