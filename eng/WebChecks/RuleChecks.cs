using System.ComponentModel;
using System.Globalization;
using System.Text.Json;

namespace Subhu.UI.WebChecks;

/// <summary>Runs the cases of rule-cases.json, which the scripts for the browser must pass too.</summary>
internal static class RuleChecks
{
    public static async Task RunAsync()
    {
        using var cases = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "rule-cases.json")));
        foreach (var item in cases.RootElement.GetProperty("parse").EnumerateArray())
        {
            await Check.Run($"parse '{Text(item, "text")}'", () =>
            {
                var isValid = Rules(item).TryParse(Text(item, "text"), Culture(item), out var value, out _);
                Check.Equal(!item.TryGetProperty("error", out _), isValid, "The result");
                Check.Equal(Number(item, "value"), value, "The value");
            });
        }

        foreach (var item in cases.RootElement.GetProperty("format").EnumerateArray())
        {
            await Check.Run($"format {Text(item, "value")}", () =>
                Check.Equal(Text(item, "text"), Rules(item).Format(Number(item, "value"), Culture(item)), "The text"));
        }

        foreach (var item in cases.RootElement.GetProperty("step").EnumerateArray())
        {
            await Check.Run($"step from {Text(item, "value")}", () =>
                Check.Equal(Number(item, "result"), Rules(item).Step(Number(item, "value"), item.GetProperty("up").GetBoolean()), "The value"));
        }

        foreach (var item in cases.RootElement.GetProperty("filter").EnumerateArray())
        {
            await Check.Run($"filter '{Text(item, "item")}' by '{Text(item, "query")}'", () => Check.Equal(
                // Known difference: .NET does not find a Devanagari consonant that a vowel sign follows, the scripts do.
                (item.TryGetProperty("dotnetMatch", out var known) ? known : item.GetProperty("match")).GetBoolean(),
                SubhuFilter.IsMatch(Text(item, "item"), Text(item, "query"), Enum.Parse<SubhuFilterMode>(Text(item, "mode")!)),
                "The match"));
        }

        // The Angular package has its own copy of the colors and sizes.
        var theme = cases.RootElement.GetProperty("theme");
        await Check.Run("colors and sizes", () =>
        {
            Check.Equal(Text(theme, "light"), SubhuPalette.Light.ToCssVariables(), "The light palette");
            Check.Equal(Text(theme, "dark"), SubhuPalette.Dark.ToCssVariables(), "The dark palette");
            Check.Equal(Text(theme, "comfortable"), SubhuMetrics.For(SubhuDensity.Comfortable).ToCssVariables(), "The comfortable sizes");
            Check.Equal(Text(theme, "compact"), SubhuMetrics.For(SubhuDensity.Compact).ToCssVariables(), "The compact sizes");
        });

        foreach (var item in cases.RootElement.GetProperty("mask").EnumerateArray())
        {
            await Check.Run($"mask {Text(item, "mask")} with '{Text(item, "text")}'", () =>
            {
                // The same steps as in SubhuMaskedTextBox for Blazor.
                var provider = new MaskedTextProvider(Text(item, "mask")!, CultureInfo.GetCultureInfo("en-US"));
                foreach (var character in Text(item, "text")!)
                {
                    var next = provider.LastAssignedPosition + 1;
                    if (next >= provider.Length || provider.IsEditPosition(next) || provider[next] != character)
                    {
                        provider.Add(character);
                    }
                }

                var last = provider.LastAssignedPosition;
                Check.Equal(Text(item, "result"), last < 0 ? "" : provider.ToString(false, true, 0, last + 1), "The text");
                Check.Equal(item.GetProperty("complete").GetBoolean(), provider.MaskCompleted, "MaskCompleted");
            });
        }
    }

    private static SubhuNumberRules Rules(JsonElement item) => new()
    {
        DecimalPlaces = item.GetProperty("places").GetInt32(),
        Minimum = Number(item, "minimum") ?? decimal.MinValue,
        Maximum = Number(item, "maximum") ?? decimal.MaxValue,
        Increment = Number(item, "increment") ?? 1m,
        ThousandsSeparator = item.TryGetProperty("grouped", out var grouped) && grouped.GetBoolean(),
    };

    // Without the settings of the Windows user, which could change the separators.
    private static CultureInfo Culture(JsonElement item) => CultureInfo.GetCultureInfo(Text(item, "culture")!);

    private static string? Text(JsonElement item, string name) => item.TryGetProperty(name, out var value) ? value.GetString() : null;

    private static decimal? Number(JsonElement item, string name) =>
        Text(item, name) is { } text ? decimal.Parse(text, CultureInfo.InvariantCulture) : null;
}
