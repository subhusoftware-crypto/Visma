using System.Globalization;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Subhu.UI.AspNetCore.Infrastructure;

namespace Subhu.UI.AspNetCore;

/// <summary>Applies a palette and density to the elements inside it. Themes can be nested.</summary>
[HtmlTargetElement("subhu-theme")]
public class SubhuThemeTagHelper : TagHelper
{
    /// <summary>The colors to use.</summary>
    public SubhuPalette Palette { get; set; } = SubhuPalette.Light;

    /// <summary>The size of controls.</summary>
    public SubhuDensity Density { get; set; }

    /// <inheritdoc />
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);
        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        SubhuCss.Add(output, "vui-theme");
        output.Attributes.SetAttribute("style", Palette.ToCssVariables() + SubhuMetrics.For(Density).ToCssVariables());
    }
}

/// <summary>A caption for an editor that has no <c>label</c> of its own.</summary>
[HtmlTargetElement("subhu-label")]
public class SubhuLabelTagHelper : TagHelper
{
    /// <summary>The <c>id</c> of the editor that the label names.</summary>
    [HtmlAttributeName("for")]
    public string? Target { get; set; }

    /// <summary>Whether the label marks a required field.</summary>
    public bool Required { get; set; }

    /// <inheritdoc />
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);
        output.TagName = "label";
        output.TagMode = TagMode.StartTagAndEndTag;
        SubhuCss.Add(output, "vui-label");
        SubhuCss.SetIf(output, "for", Target is not null, Target);
        if (Required)
        {
            output.PostContent.AppendHtml(Markup.RequiredMark(hidden: false));
        }
    }
}

/// <summary>A message with the symbol of its severity. Nothing is shown while the text is empty.</summary>
[HtmlTargetElement("subhu-validation-message", TagStructure = TagStructure.NormalOrSelfClosing)]
public class SubhuValidationMessageTagHelper : TagHelper
{
    /// <summary>The message.</summary>
    public string? Text { get; set; }

    /// <summary>The severity of the message.</summary>
    public SubhuSeverity Severity { get; set; } = SubhuSeverity.Error;

    /// <inheritdoc />
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);
        if (string.IsNullOrEmpty(Text))
        {
            output.SuppressOutput();
            return;
        }

        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        SubhuCss.Add(output, "vui-message vui-severity-" + Markup.CssName(Severity));
        output.Content.SetHtmlContent(Markup.SeverityIcon(Severity)).AppendHtml(Markup.Element("span").WithText(Text));
    }
}

/// <summary>A short status or count.</summary>
[HtmlTargetElement("subhu-badge")]
public class SubhuBadgeTagHelper : TagHelper
{
    /// <summary>The severity, which sets the color.</summary>
    public SubhuSeverity Severity { get; set; }

    /// <inheritdoc />
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);
        output.TagName = "span";
        output.TagMode = TagMode.StartTagAndEndTag;
        SubhuCss.Add(output, "vui-badge vui-severity-" + Markup.CssName(Severity));
    }
}

/// <summary>Shows how much of a task is done.</summary>
[HtmlTargetElement("subhu-progress-bar", TagStructure = TagStructure.NormalOrSelfClosing)]
public class SubhuProgressBarTagHelper : TagHelper
{
    /// <summary>The completed amount, from 0 to <see cref="Maximum"/>.</summary>
    public double Value { get; set; }

    /// <summary>The amount that means complete. It must be more than zero.</summary>
    public double Maximum { get; set; } = 100;

    /// <summary>Whether the amount of work is unknown.</summary>
    public bool IsIndeterminate { get; set; }

    /// <summary>What the progress is about, for screen readers.</summary>
    public string? Label { get; set; }

    /// <inheritdoc />
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(Maximum);

        var value = Math.Clamp(Value, 0, Maximum);
        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        SubhuCss.Add(output, IsIndeterminate ? "vui-progress vui-indeterminate" : "vui-progress");
        output.Attributes.SetAttribute("role", "progressbar");
        output.Attributes.SetAttribute("aria-valuemin", "0");
        output.Attributes.SetAttribute("aria-valuemax", Text(Maximum));
        SubhuCss.SetIf(output, "aria-label", Label is not null, Label);
        SubhuCss.SetIf(output, "aria-valuenow", !IsIndeterminate, Text(value));
        output.Content.SetHtmlContent(Markup.Element("div", ("style", IsIndeterminate ? null : $"width:{Text(value / Maximum * 100)}%")));
    }

    private static string Text(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}

/// <summary>
/// Describes a control when the pointer or the focus is on it. A <see cref="SubhuButtonTagHelper"/> inside it refers to the
/// text by itself. For another control, set <see cref="Id"/> and the same value in its <c>aria-describedby</c>.
/// </summary>
[HtmlTargetElement("subhu-tool-tip")]
public class SubhuToolTipTagHelper : TagHelper
{
    /// <summary>The text to show.</summary>
    public string? Text { get; set; }

    /// <summary>The <c>id</c> of the text. A unique value is generated when it is not set.</summary>
    public string? Id { get; set; }

    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(output);

        var id = Id ?? "vui-" + context.UniqueId;
        context.Items[typeof(SubhuToolTipTagHelper)] = id;
        IHtmlContent content = await output.GetChildContentAsync().ConfigureAwait(false);
        output.TagName = "span";
        output.TagMode = TagMode.StartTagAndEndTag;
        SubhuCss.Add(output, "vui-tooltip-host");
        output.Content.SetHtmlContent(content).AppendHtml(
            Markup.Element("span", ("id", id), ("role", "tooltip"), ("class", "vui-tooltip")).WithText(Text));
    }
}
