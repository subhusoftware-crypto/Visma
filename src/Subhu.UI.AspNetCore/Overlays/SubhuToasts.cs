using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Subhu.UI.AspNetCore.Infrastructure;

namespace Subhu.UI.AspNetCore;

/// <summary>Shows short messages after the next page load, also after a redirect.</summary>
public static class SubhuToastExtensions
{
    private const string Key = "Subhu.UI.Toasts";

    /// <summary>
    /// Adds a toast. It appears in the <see cref="SubhuToastHostTagHelper"/> of the next page that has one. From JavaScript,
    /// use the function <c>toast</c> of the script.
    /// </summary>
    /// <param name="tempData">The temporary data of the page or controller.</param>
    /// <param name="message">The message.</param>
    /// <param name="severity">The meaning of the message. An error stays until the user closes it.</param>
    public static void AddSubhuToast(this ITempDataDictionary tempData, string message, SubhuSeverity severity = SubhuSeverity.Info)
    {
        ArgumentNullException.ThrowIfNull(tempData);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        var toasts = Read(tempData.Peek(Key));
        toasts.Add(new Toast(message, severity));
        tempData[Key] = JsonSerializer.Serialize(toasts);
    }

    internal static List<Toast> TakeSubhuToasts(this ITempDataDictionary tempData) => Read(tempData[Key]);

    private static List<Toast> Read(object? value) =>
        value is string json ? JsonSerializer.Deserialize<List<Toast>>(json) ?? [] : [];

    internal sealed record Toast(string Text, SubhuSeverity Severity);
}

/// <summary>The place where toasts appear. Put one in the layout.</summary>
[HtmlTargetElement("subhu-toast-host", TagStructure = TagStructure.NormalOrSelfClosing)]
public class SubhuToastHostTagHelper : TagHelper
{
    /// <summary>The view that contains the host.</summary>
    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext ViewContext { get; set; } = null!;

    /// <inheritdoc />
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);

        // Two live regions that always exist: screen readers miss messages in a region that is added together with them.
        var errors = Markup.Element("div", ("aria-live", "assertive"));
        var others = Markup.Element("div", ("aria-live", "polite"));
        foreach (var toast in ViewContext.TempData.TakeSubhuToasts())
        {
            (toast.Severity == SubhuSeverity.Error ? errors : others).With(
                Markup.Element("div", ("class", "vui-toast vui-severity-" + Markup.CssName(toast.Severity)))
                    .With(Markup.SeverityIcon(toast.Severity), Markup.Element("span").WithText(toast.Text), Markup.CloseButton()));
        }

        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        SubhuCss.Add(output, "vui-toasts");
        output.Attributes.SetAttribute("role", "region");
        output.Attributes.SetAttribute("aria-label", SubhuText.Get(SubhuTextKey.Notifications));
        output.Content.SetHtmlContent(errors).AppendHtml(others);
    }
}
