using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Subhu.UI.AspNetCore.Infrastructure;

namespace Subhu.UI.AspNetCore;

/// <summary>
/// A modal dialog. Open it with <see cref="SubhuButtonTagHelper.OpensDialog"/> or with <c>openDialog(id)</c> of the script.
/// </summary>
[HtmlTargetElement("subhu-dialog", Attributes = "id")]
public class SubhuDialogTagHelper : TagHelper
{
    /// <summary>The <c>id</c> of the dialog.</summary>
    public string Id { get; set; } = "";

    /// <summary>The title.</summary>
    public string? Title { get; set; }

    /// <summary>An optional severity symbol before the title.</summary>
    public SubhuSeverity? Severity { get; set; }

    /// <summary>Whether the dialog opens with the page, for example to show the errors of a form inside it.</summary>
    public bool Open { get; set; }

    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(output);

        var footer = new HtmlContentBuilder();
        context.Items[typeof(SubhuDialogTagHelper)] = footer;
        var body = await output.GetChildContentAsync().ConfigureAwait(false);

        output.TagName = "dialog";
        output.TagMode = TagMode.StartTagAndEndTag;
        SubhuCss.Add(output, "vui-dialog");
        output.Attributes.SetAttribute("id", Id);
        output.Attributes.SetAttribute("aria-labelledby", Id + "-title");
        SubhuCss.SetIf(output, "data-vui-start-open", Open, "");
        // The native element keeps focus inside, makes the page behind it inert and returns focus when it closes.
        output.Content.SetHtmlContent(Markup.Element("header").With(
            Severity is { } severity ? Markup.SeverityIcon(severity) : null,
            Markup.Element("h2", ("id", Id + "-title")).WithText(Title),
            Markup.CloseButton()));
        output.Content.AppendHtml(Markup.Element("div", ("class", "vui-dialog-body")).With(body));
        if (footer.Count > 0)
        {
            output.Content.AppendHtml(Markup.Element("footer").With(footer));
        }
    }
}

/// <summary>
/// The buttons of a dialog. Give the safe choice the <c>autofocus</c> attribute when an action cannot be undone.
/// </summary>
[HtmlTargetElement("subhu-dialog-footer")]
public class SubhuDialogFooterTagHelper : TagHelper
{
    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(output);

        if (!context.Items.TryGetValue(typeof(SubhuDialogTagHelper), out var footer))
        {
            throw new InvalidOperationException("Put subhu-dialog-footer inside subhu-dialog.");
        }

        ((HtmlContentBuilder)footer).AppendHtml(await output.GetChildContentAsync().ConfigureAwait(false));
        output.SuppressOutput();
    }
}
