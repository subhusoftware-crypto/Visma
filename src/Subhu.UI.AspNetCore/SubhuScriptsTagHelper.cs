using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Subhu.UI.AspNetCore.Infrastructure;

namespace Subhu.UI.AspNetCore;

/// <summary>
/// Adds the script of the package, with the texts and number format of the request. Put it once at the end of the layout. Extra
/// attributes, such as <c>nonce</c>, go to the script element.
/// </summary>
/// <param name="urls">Creates addresses inside the application.</param>
[HtmlTargetElement("subhu-scripts", TagStructure = TagStructure.NormalOrSelfClosing)]
public class SubhuScriptsTagHelper(IUrlHelperFactory urls) : TagHelper
{
    private static readonly SubhuTextKey[] Texts =
    [
        SubhuTextKey.NoMatches, SubhuTextKey.MoreMatches, SubhuTextKey.ShowList, SubhuTextKey.InvalidNumber, SubhuTextKey.IncompleteInput,
        SubhuTextKey.InvalidDate, SubhuTextKey.InvalidTime, SubhuTextKey.OutOfRange, SubhuTextKey.Close, SubhuTextKey.Info, SubhuTextKey.Success,
        SubhuTextKey.Warning, SubhuTextKey.Error,
    ];

    /// <summary>The view that contains the script.</summary>
    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext ViewContext { get; set; } = null!;

    /// <inheritdoc />
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);

        var culture = CultureInfo.CurrentCulture;
        var number = culture.NumberFormat;
        var settings = new
        {
            texts = Texts.ToDictionary(key => key.ToString(), SubhuText.Get),
            format = new
            {
                @decimal = number.NumberDecimalSeparator,
                group = number.NumberGroupSeparator,
                groupSizes = number.NumberGroupSizes,
                negative = number.NegativeSign,
                date = culture.DateTimeFormat.DateSeparator,
                time = culture.DateTimeFormat.TimeSeparator,
            },
        };

        // The default encoder of System.Text.Json escapes < and &, so the text cannot end the script element.
        var data = Markup.Element("script", ("type", "application/json"), ("id", "vui-settings"));
        data.InnerHtml.AppendHtml(JsonSerializer.Serialize(settings));
        output.PreElement.AppendHtml(data);
        output.TagName = "script";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("type", "module");
        output.Attributes.SetAttribute("src", urls.GetUrlHelper(ViewContext).Content("~/_content/Subhu.UI.AspNetCore/subhu-ui.js"));
    }
}
