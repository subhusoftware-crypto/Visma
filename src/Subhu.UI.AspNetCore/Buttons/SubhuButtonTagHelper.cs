using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Subhu.UI.AspNetCore.Infrastructure;

namespace Subhu.UI.AspNetCore;

/// <summary>A button.</summary>
[HtmlTargetElement("subhu-button")]
public class SubhuButtonTagHelper : TagHelper
{
    /// <summary>The visual weight of the button.</summary>
    public SubhuButtonKind Kind { get; set; }

    /// <summary>The HTML button type: <c>button</c>, <c>submit</c> or <c>reset</c>.</summary>
    public string Type { get; set; } = "button";

    /// <summary>Whether the button is unavailable.</summary>
    public bool Disabled { get; set; }

    /// <summary>Whether the action is running. The script then ignores clicks. The button keeps focus.</summary>
    public bool Busy { get; set; }

    /// <summary>The <c>id</c> of a <see cref="SubhuDialogTagHelper"/> to open.</summary>
    public string? OpensDialog { get; set; }

    /// <summary>Whether the button closes the dialog that contains it.</summary>
    public bool ClosesDialog { get; set; }

    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(output);

        output.TagName = "button";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("type", Type);
        SubhuCss.Add(output, "vui-button vui-button-" + Markup.CssName(Kind));
        SubhuCss.SetIf(output, "disabled", Disabled, "disabled");
        SubhuCss.SetIf(output, "aria-busy", Busy, "true");
        SubhuCss.SetIf(output, "data-vui-close", ClosesDialog, "");
        SubhuCss.SetIf(output, "data-vui-open", OpensDialog is not null, OpensDialog);
        if (context.Items.TryGetValue(typeof(SubhuToolTipTagHelper), out var toolTipId) && !output.Attributes.ContainsName("aria-describedby"))
        {
            output.Attributes.SetAttribute("aria-describedby", toolTipId);
        }

        if (Busy)
        {
            output.PreContent.AppendHtml(Markup.Element("span", ("class", "vui-spinner"), ("role", "img"), ("aria-label", SubhuText.Get(SubhuTextKey.Busy))));
        }

        output.Content = await output.GetChildContentAsync().ConfigureAwait(false);
    }
}

/// <summary>
/// A button with a menu of related actions. Put <see cref="SubhuMenuItemTagHelper"/> elements inside it. The menu needs JavaScript.
/// </summary>
[HtmlTargetElement("subhu-split-button")]
[RestrictChildren("subhu-menu-item")]
public class SubhuSplitButtonTagHelper : TagHelper
{
    /// <summary>The caption of the main action.</summary>
    public string Text { get; set; } = "";

    /// <summary>The visual weight of the button.</summary>
    public SubhuButtonKind Kind { get; set; }

    /// <summary>The HTML type of the main button: <c>button</c> or <c>submit</c>.</summary>
    public string Type { get; set; } = "button";

    /// <summary>Whether the button and its menu are unavailable.</summary>
    public bool Disabled { get; set; }

    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(output);

        var items = new List<TagBuilder>();
        context.Items[typeof(SubhuSplitButtonTagHelper)] = items;
        await output.GetChildContentAsync().ConfigureAwait(false);

        var menuId = "vui-" + context.UniqueId;
        for (var i = 0; i < items.Count; i++)
        {
            items[i].Attributes["id"] = menuId + "-" + i.ToString(CultureInfo.InvariantCulture);
        }

        var kind = "vui-button-" + Markup.CssName(Kind);
        output.TagName = "span";
        output.TagMode = TagMode.StartTagAndEndTag;
        SubhuCss.Add(output, "vui-split");
        output.Attributes.SetAttribute("data-vui-split", "");
        output.Content.SetHtmlContent(Markup.Element("button", ("type", Type), ("class", "vui-button " + kind), ("disabled", Markup.Flag(Disabled))).WithText(Text));
        output.Content.AppendHtml(Markup.Element(
            "button",
            ("id", menuId + "-toggle"),
            ("type", "button"),
            ("class", "vui-button vui-split-toggle " + kind),
            ("disabled", Markup.Flag(Disabled)),
            ("aria-label", SubhuText.Get(SubhuTextKey.MoreActions)),
            ("aria-haspopup", "menu"),
            ("aria-expanded", "false"),
            ("aria-controls", menuId)).With(Markup.Chevron()));
        output.Content.AppendHtml(Markup.Element(
            "ul",
            ("id", menuId),
            ("class", "vui-popup vui-options vui-menu"),
            ("role", "menu"),
            ("tabindex", "-1"),
            ("aria-labelledby", menuId + "-toggle"),
            ("hidden", "")).With([.. items]));
    }
}

/// <summary>
/// An entry of a <see cref="SubhuSplitButtonTagHelper"/>. It opens <see cref="Href"/>, or raises the event <c>vui:select</c>
/// with <see cref="Value"/> in <c>event.detail.value</c>.
/// </summary>
[HtmlTargetElement("subhu-menu-item", ParentTag = "subhu-split-button")]
public class SubhuMenuItemTagHelper : TagHelper
{
    /// <summary>The address to open.</summary>
    public string? Href { get; set; }

    /// <summary>The value reported by the event.</summary>
    public string? Value { get; set; }

    /// <summary>Whether the entry is unavailable.</summary>
    public bool Disabled { get; set; }

    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(output);

        var content = await output.GetChildContentAsync().ConfigureAwait(false);
        output.SuppressOutput();
        if (context.Items.TryGetValue(typeof(SubhuSplitButtonTagHelper), out var items))
        {
            ((List<TagBuilder>)items).Add(Markup.Element(
                "li",
                ("role", "menuitem"),
                ("data-vui-href", Href),
                ("data-vui-value", Value),
                ("aria-disabled", Markup.AriaTrue(Disabled))).With(content));
        }
    }
}
