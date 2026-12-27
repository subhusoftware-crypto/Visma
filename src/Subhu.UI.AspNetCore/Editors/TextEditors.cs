using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Subhu.UI.AspNetCore.Infrastructure;

namespace Subhu.UI.AspNetCore;

/// <summary>The base of editors for text.</summary>
public abstract class SubhuTextEditorTagHelper : SubhuEditorTagHelper
{
    private protected SubhuTextEditorTagHelper()
    {
    }

    /// <summary>The hint shown while the editor is empty. It does not replace a label. The default is the prompt of the property.</summary>
    public string? Placeholder { get; set; }

    /// <summary>
    /// The largest number of characters the user can type. The default comes from <c>[StringLength]</c> or <c>[MaxLength]</c>.
    /// </summary>
    [HtmlAttributeName("maxlength")]
    public int? MaxLength { get; set; }

    private protected string? Hint => Placeholder ?? For?.Metadata.Placeholder;

    private protected string? Limit
    {
        get
        {
            var limit = MaxLength ?? Attribute<StringLengthAttribute>()?.MaximumLength ?? Attribute<MaxLengthAttribute>()?.Length;
            return limit > 0 ? limit.Value.ToString(CultureInfo.InvariantCulture) : null;
        }
    }

    private protected string? Text => CurrentText(value => Convert.ToString(value, CultureInfo.CurrentCulture));
}

/// <summary>A single-line text editor.</summary>
[HtmlTargetElement("subhu-text-box", TagStructure = TagStructure.NormalOrSelfClosing)]
public class SubhuTextBoxTagHelper : SubhuTextEditorTagHelper
{
    /// <summary>
    /// The HTML input type, for example <c>text</c>, <c>email</c>, <c>tel</c> or <c>password</c>. The default follows
    /// <c>[DataType]</c>, <c>[EmailAddress]</c>, <c>[Phone]</c> and <c>[Url]</c>. The value of a password is never sent to the browser.
    /// </summary>
    public string? Type { get; set; }

    private protected override IHtmlContent CreateEditor(IReadOnlyDictionary<string, string?> extraAttributes, string? extraClass)
    {
        var type = Type ?? For?.Metadata.DataTypeName switch
        {
            nameof(DataType.EmailAddress) => "email",
            nameof(DataType.PhoneNumber) => "tel",
            nameof(DataType.Url) => "url",
            nameof(DataType.Password) => "password",
            _ => "text",
        };
        var isPassword = type.Equals("password", StringComparison.OrdinalIgnoreCase);
        var input = Markup.Element("input", ("type", type), ("value", isPassword ? null : Text ?? ""), ("placeholder", Hint), ("maxlength", Limit));
        return Complete(input, "vui-input", extraAttributes, extraClass);
    }
}

/// <summary>A text editor with several lines.</summary>
[HtmlTargetElement("subhu-text-area", TagStructure = TagStructure.NormalOrSelfClosing)]
public class SubhuTextAreaTagHelper : SubhuTextEditorTagHelper
{
    /// <summary>The number of visible lines.</summary>
    public int Rows { get; set; } = 4;

    private protected override IHtmlContent CreateEditor(IReadOnlyDictionary<string, string?> extraAttributes, string? extraClass)
    {
        var area = Markup.Element("textarea", ("rows", Rows.ToString(CultureInfo.InvariantCulture)), ("placeholder", Hint), ("maxlength", Limit));
        // A browser drops the first line break of a text area, so one is added.
        area.InnerHtml.AppendHtml("\n").Append(Text ?? "");
        return Complete(area, "vui-input vui-textarea", extraAttributes, extraClass);
    }
}

/// <summary>A text editor that accepts only characters that fit a pattern.</summary>
[HtmlTargetElement("subhu-masked-text-box", TagStructure = TagStructure.NormalOrSelfClosing)]
public class SubhuMaskedTextBoxTagHelper : SubhuTextEditorTagHelper
{
    /// <summary>
    /// The input pattern in the language of <see cref="System.ComponentModel.MaskedTextProvider"/>, for example
    /// <c>(000) 000-0000</c>. The browser applies it while the user types. Validate the posted value on the server as well.
    /// </summary>
    public string Mask { get; set; } = "";

    private protected override IHtmlContent CreateEditor(IReadOnlyDictionary<string, string?> extraAttributes, string? extraClass)
    {
        var hint = Hint ?? (Mask.Length > 0 ? new System.ComponentModel.MaskedTextProvider(Mask, CultureInfo.CurrentCulture).ToDisplayString() : null);
        var input = Markup.Element("input", ("type", "text"), ("value", Text ?? ""), ("placeholder", hint), ("autocomplete", "off"), ("data-vui-mask", Mask));
        return Complete(input, "vui-input", extraAttributes, extraClass);
    }
}

/// <summary>A text editor that suggests texts. The user can also type another text.</summary>
[HtmlTargetElement("subhu-auto-complete", TagStructure = TagStructure.NormalOrSelfClosing)]
public class SubhuAutoCompleteTagHelper : SubhuTextEditorTagHelper
{
    /// <summary>The texts to suggest. All are part of the page, so use <see cref="Source"/> for long lists.</summary>
    public IEnumerable<string>? Suggestions { get; set; }

    /// <summary>
    /// The address that returns suggestions as a JSON array of texts. The typed text is in the query parameter <c>q</c>. A new
    /// key press cancels the previous request.
    /// </summary>
    public string? Source { get; set; }

    /// <summary>How <see cref="Suggestions"/> are compared with the typed text.</summary>
    public SubhuFilterMode FilterMode { get; set; }

    /// <summary>The number of characters to type before suggestions appear.</summary>
    public int MinimumLength { get; set; } = 1;

    /// <summary>The largest number of suggestions shown.</summary>
    public int MaximumSuggestions { get; set; } = 50;

    private protected override IHtmlContent CreateEditor(IReadOnlyDictionary<string, string?> extraAttributes, string? extraClass)
    {
        var listId = InputId + "-suggestions";
        var input = Markup.Element(
            "input",
            ("type", "text"),
            ("value", Text ?? ""),
            ("placeholder", Hint),
            ("maxlength", Limit),
            ("autocomplete", "off"),
            ("list", Suggestions is null ? null : listId),
            ("data-vui-autocomplete", Source ?? ""),
            ("data-vui-filter", Markup.CssName(FilterMode)),
            ("data-vui-minimum-length", MinimumLength.ToString(CultureInfo.InvariantCulture)),
            ("data-vui-maximum-rows", MaximumSuggestions.ToString(CultureInfo.InvariantCulture)));
        var group = Markup.Element("span", ("class", "vui-group")).With(Complete(input, "vui-input", extraAttributes, extraClass));
        if (Suggestions is not null)
        {
            // Without JavaScript the browser shows this list itself.
            var list = Markup.Element("datalist", ("id", listId));
            foreach (var suggestion in Suggestions)
            {
                list.With(Markup.Element("option", ("value", suggestion)));
            }

            group.With(list);
        }

        return group;
    }
}
