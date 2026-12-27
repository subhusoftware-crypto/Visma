using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Subhu.UI.AspNetCore.Infrastructure;

namespace Subhu.UI.AspNetCore;

/// <summary>
/// An editor for numbers in the culture of the request. It is posted without group separators, so it binds to every built-in
/// number type.
/// </summary>
[HtmlTargetElement("subhu-numeric-box", TagStructure = TagStructure.NormalOrSelfClosing)]
public class SubhuNumericBoxTagHelper : SubhuEditorTagHelper
{
    /// <summary>The smallest accepted value. The default comes from <c>[Range]</c>.</summary>
    public decimal? Minimum { get; set; }

    /// <summary>The largest accepted value. The default comes from <c>[Range]</c>.</summary>
    public decimal? Maximum { get; set; }

    /// <summary>The amount added or removed by the buttons and by the Up and Down keys.</summary>
    public decimal Increment { get; set; } = 1m;

    /// <summary>The number of decimals kept and shown.</summary>
    public int DecimalPlaces { get; set; }

    /// <summary>Whether the formatted value contains group separators.</summary>
    public bool ThousandsSeparator { get; set; }

    /// <summary>The hint shown while the editor is empty. It does not replace a label. The default is the prompt of the property.</summary>
    public string? Placeholder { get; set; }

    private protected override IHtmlContent CreateEditor(IReadOnlyDictionary<string, string?> extraAttributes, string? extraClass)
    {
        var range = Attribute<RangeAttribute>();
        var minimum = Minimum ?? Limit(range?.Minimum);
        var maximum = Maximum ?? Limit(range?.Maximum);

        // Group separators are added in the browser and removed again when the form is posted: int does not accept them.
        var rules = new SubhuNumberRules { DecimalPlaces = DecimalPlaces };
        var text = CurrentText(value => rules.Format(Convert.ToDecimal(value, CultureInfo.InvariantCulture), CultureInfo.CurrentCulture));
        var input = Markup.Element(
            "input",
            ("type", "text"),
            ("value", text ?? ""),
            ("role", "spinbutton"),
            ("inputmode", "decimal"),
            ("autocomplete", "off"),
            ("placeholder", Placeholder ?? For?.Metadata.Placeholder),
            ("aria-valuemin", Number(minimum)),
            ("aria-valuemax", Number(maximum)),
            ("data-vui-number", ""),
            ("data-vui-increment", Number(Increment)),
            ("data-vui-decimals", DecimalPlaces.ToString(CultureInfo.InvariantCulture)),
            ("data-vui-grouped", Markup.Flag(ThousandsSeparator)));
        // Hidden until the script makes them work. The keyboard uses the Up and Down keys, so they stay out of the tab order.
        var spin = Markup.Element("span", ("class", "vui-spin"), ("hidden", "")).With(
            SpinButton(SubhuTextKey.Increase, up: true),
            SpinButton(SubhuTextKey.Decrease, up: false));
        return Markup.Element("span", ("class", "vui-group")).With(Complete(input, "vui-input vui-number", extraAttributes, extraClass), spin);
    }

    private Microsoft.AspNetCore.Mvc.Rendering.TagBuilder SpinButton(SubhuTextKey text, bool up) =>
        Markup.Element("button", ("type", "button"), ("tabindex", "-1"), ("aria-label", SubhuText.Get(text)), ("disabled", Markup.Flag(Disabled || ReadOnly)))
            .With(Markup.Chevron(up));

    private static decimal? Limit(object? value)
    {
        if (value is null)
        {
            return null;
        }

        try
        {
            return Convert.ToDecimal(value, CultureInfo.InvariantCulture);
        }
        catch (Exception exception) when (exception is OverflowException or FormatException or InvalidCastException)
        {
            // [Range(0, double.MaxValue)] is a common way to write "no limit".
            return null;
        }
    }
}

/// <summary>An editor for a date. The browser draws the calendar.</summary>
[HtmlTargetElement("subhu-date-picker", TagStructure = TagStructure.NormalOrSelfClosing)]
public class SubhuDatePickerTagHelper : SubhuEditorTagHelper
{
    private const string Format = "yyyy-MM-dd";

    /// <summary>The earliest date that the browser accepts. Validate the posted value on the server as well.</summary>
    public DateOnly? Minimum { get; set; }

    /// <summary>The latest date that the browser accepts. Validate the posted value on the server as well.</summary>
    public DateOnly? Maximum { get; set; }

    private protected override IHtmlContent CreateEditor(IReadOnlyDictionary<string, string?> extraAttributes, string? extraClass)
    {
        var text = CurrentText(value => (value as IFormattable)?.ToString(Format, CultureInfo.InvariantCulture));
        var input = Markup.Element(
            "input",
            ("type", "date"),
            ("value", text ?? ""),
            ("min", Minimum?.ToString(Format, CultureInfo.InvariantCulture)),
            ("max", Maximum?.ToString(Format, CultureInfo.InvariantCulture)));
        return new HtmlContentBuilder().AppendHtml(Complete(input, "vui-input", extraAttributes, extraClass)).AppendHtml(InvariantMarker() ?? (IHtmlContent)HtmlString.Empty);
    }
}

/// <summary>An editor for a time of day.</summary>
[HtmlTargetElement("subhu-time-picker", TagStructure = TagStructure.NormalOrSelfClosing)]
public class SubhuTimePickerTagHelper : SubhuEditorTagHelper
{
    private protected override IHtmlContent CreateEditor(IReadOnlyDictionary<string, string?> extraAttributes, string? extraClass)
    {
        var text = CurrentText(value => value is TimeSpan span
            ? span.ToString(@"hh\:mm", CultureInfo.InvariantCulture)
            : (value as IFormattable)?.ToString("HH:mm", CultureInfo.InvariantCulture));
        var input = Markup.Element("input", ("type", "time"), ("value", text ?? ""));
        return new HtmlContentBuilder().AppendHtml(Complete(input, "vui-input", extraAttributes, extraClass)).AppendHtml(InvariantMarker() ?? (IHtmlContent)HtmlString.Empty);
    }
}

/// <summary>A check box for a Boolean property.</summary>
[HtmlTargetElement("subhu-check-box", TagStructure = TagStructure.NormalOrSelfClosing)]
public class SubhuCheckBoxTagHelper : SubhuEditorTagHelper
{
    private protected override bool HasInlineLabel => true;

    private protected virtual string CssClass => "vui-checkbox";

    private protected virtual string? Role => null;

    private protected override IHtmlContent CreateEditor(IReadOnlyDictionary<string, string?> extraAttributes, string? extraClass)
    {
        // The form posts "true,false" for a checked box, because of the hidden field.
        var isChecked = CurrentText(value => value is true ? "true" : "false")?.Split(',')[0].Equals("true", StringComparison.OrdinalIgnoreCase) == true;
        var input = Markup.Element("input", ("type", "checkbox"), ("value", "true"), ("role", Role), ("checked", Markup.Flag(isChecked)));
        var label = Markup.Element("label", ("class", "vui-check")).With(
            Complete(input, CssClass, extraAttributes, extraClass, hasReadOnly: false),
            Markup.Element("span").WithText(Caption).With(IsRequired ? Markup.RequiredMark(hidden: true) : null));

        // A browser posts nothing for a box that is not checked, so a hidden field posts the false.
        return new HtmlContentBuilder().AppendHtml(label)
            .AppendHtml(FieldName is null || Disabled ? HtmlString.Empty : Hidden(ReadOnly && isChecked ? "true" : "false"));
    }
}

/// <summary>A switch for a Boolean property.</summary>
[HtmlTargetElement("subhu-toggle-switch", TagStructure = TagStructure.NormalOrSelfClosing)]
public class SubhuToggleSwitchTagHelper : SubhuCheckBoxTagHelper
{
    private protected override string CssClass => "vui-switch";

    private protected override string? Role => "switch";
}
