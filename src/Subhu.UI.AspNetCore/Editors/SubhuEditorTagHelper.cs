using System.Globalization;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.DependencyInjection;
using Subhu.UI.AspNetCore.Infrastructure;

namespace Subhu.UI.AspNetCore;

/// <summary>
/// The base of all Subhu editors for MVC and Razor Pages. It takes the name, value, label, limits and errors of a field from the
/// model, and adds the label, help text and error messages around the editor.
/// </summary>
public abstract class SubhuEditorTagHelper : TagHelper
{
    private protected SubhuEditorTagHelper()
    {
    }

    /// <summary>The model property to edit, for example <c>asp-for="Input.Name"</c>. Without it, set <see cref="Name"/>.</summary>
    [HtmlAttributeName("asp-for")]
    public ModelExpression? For { get; set; }

    /// <summary>The name of the posted field. The default comes from <see cref="For"/>.</summary>
    public string? Name { get; set; }

    /// <summary>The value to show. The default comes from <see cref="For"/>.</summary>
    public object? Value { get; set; }

    /// <summary>The <c>id</c> of the input element. The default comes from the name.</summary>
    public string? Id { get; set; }

    /// <summary>The caption. The default is the display name of the property.</summary>
    public string? Label { get; set; }

    /// <summary>A short explanation shown below the editor. The default is the description of the property.</summary>
    public string? HelpText { get; set; }

    /// <summary>An error set by the application. The errors in <c>ModelState</c> are shown as well.</summary>
    public string? ErrorText { get; set; }

    /// <summary>Whether the editor is unavailable. The browser does not post it.</summary>
    public bool Disabled { get; set; }

    /// <summary>Whether the user can read and copy, but not change, the value. The browser posts it.</summary>
    [HtmlAttributeName("readonly")]
    public bool ReadOnly { get; set; }

    /// <summary>
    /// Whether the caption marks the field as required. The default is <see langword="true"/> for a property with
    /// <c>[Required]</c>. This does not validate the value.
    /// </summary>
    public bool? Required { get; set; }

    /// <summary>The view that contains the editor.</summary>
    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext ViewContext { get; set; } = null!;

    private protected string? FieldName { get; private set; }

    private protected string InputId { get; private set; } = "";

    private protected string DescriptionId => InputId + "-description";

    private protected string? Caption { get; private set; }

    private protected bool IsRequired { get; private set; }

    private protected IReadOnlyList<string> Errors { get; private set; } = [];

    private protected string? DescribedBy => InputId.Length > 0 ? DescriptionId : null;

    /// <summary>Whether the caption is a part of the editor, as in a check box.</summary>
    private protected virtual bool HasInlineLabel => false;

    /// <summary>The element that the caption names. A group has its own caption.</summary>
    private protected virtual string? LabelTarget => InputId;

    /// <summary>Creates the editor. The caller adds the label and messages.</summary>
    private protected abstract IHtmlContent CreateEditor(IReadOnlyDictionary<string, string?> extraAttributes, string? extraClass);

    /// <inheritdoc />
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(output);
        Prepare(context.UniqueId);

        // Attributes that are not parameters, such as autofocus and data-*, belong to the input and not to the frame around it.
        var extra = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        string? extraClass = null;
        foreach (var attribute in output.Attributes)
        {
            var text = AttributeText(attribute.Value);
            if (attribute.Name.Equals("class", StringComparison.OrdinalIgnoreCase))
            {
                extraClass = text;
            }
            else
            {
                extra[attribute.Name] = text;
            }
        }

        output.Attributes.Clear();
        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", Errors.Count > 0 ? "vui-field vui-invalid" : "vui-field");
        output.Attributes.SetAttribute("data-vui-field", FieldName ?? "");
        if (!HasInlineLabel && !string.IsNullOrEmpty(Caption))
        {
            output.Content.AppendHtml(Markup.Label(InputId + "-label", LabelTarget, Caption, IsRequired));
        }

        output.Content.AppendHtml(CreateEditor(extra, extraClass));
        output.Content.AppendHtml(CreateDescription());
    }

    private void Prepare(string uniqueId)
    {
        var templateInfo = ViewContext.ViewData.TemplateInfo;
        FieldName = Name ?? (For is null ? null : templateInfo.GetFullHtmlFieldName(For.Name));
        if (string.IsNullOrEmpty(FieldName))
        {
            FieldName = null;
        }

        InputId = Id ?? (FieldName is null ? "vui-" + uniqueId : TagBuilder.CreateSanitizedId(FieldName, "_"));
        Caption = Label ?? (For is null ? null : For.Metadata.DisplayName ?? For.Metadata.PropertyName);
        HelpText ??= For?.Metadata.Description;
        IsRequired = Required ?? Attribute<System.ComponentModel.DataAnnotations.RequiredAttribute>() is not null;

        var errors = new List<string>();
        if (!string.IsNullOrEmpty(ErrorText))
        {
            errors.Add(ErrorText);
        }

        if (Entry is { } entry)
        {
            foreach (var error in entry.Errors)
            {
                errors.Add(error.ErrorMessage.Length > 0 ? error.ErrorMessage : SubhuText.Get(SubhuTextKey.InvalidInput));
            }
        }

        Errors = errors;
    }

    private protected ModelStateEntry? Entry =>
        FieldName is not null && ViewContext.ViewData.ModelState.TryGetValue(FieldName, out var entry) ? entry : null;

    private protected object? ModelValue => Value ?? For?.Model;

    /// <summary>What the user typed when the form comes back with errors, or else the formatted value of the model.</summary>
    private protected string? CurrentText(Func<object, string?> format) =>
        Entry is { AttemptedValue: { } attempted } ? attempted : ModelValue is { } value ? format(value) : null;

    /// <summary>Returns a validation attribute of the property.</summary>
    private protected TAttribute? Attribute<TAttribute>()
        where TAttribute : Attribute =>
        For?.Metadata is Microsoft.AspNetCore.Mvc.ModelBinding.Metadata.DefaultModelMetadata metadata
            ? metadata.Attributes.Attributes.OfType<TAttribute>().FirstOrDefault()
            : null;

    /// <summary>Adds what every input needs: name, state, ARIA attributes, client validation rules and extra attributes.</summary>
    private protected TagBuilder Complete(TagBuilder input, string cssClass, IReadOnlyDictionary<string, string?> extra, string? extraClass, bool hasReadOnly = true)
    {
        Set("id", InputId);
        Set("name", FieldName);
        Set("disabled", Markup.Flag(Disabled || (ReadOnly && !hasReadOnly)));
        Set("readonly", Markup.Flag(ReadOnly && hasReadOnly));
        Set("aria-required", Markup.AriaTrue(IsRequired));
        Set("aria-invalid", Markup.AriaTrue(Errors.Count > 0));
        Set("aria-describedby", DescribedBy);

        if (For is not null && !Disabled && !ReadOnly)
        {
            ViewContext.HttpContext.RequestServices.GetRequiredService<ValidationHtmlAttributeProvider>()
                .AddAndTrackValidationAttributes(ViewContext, For.ModelExplorer, For.Name, input.Attributes);
        }

        foreach (var (name, value) in extra)
        {
            input.Attributes[name] = name.Equals("aria-describedby", StringComparison.OrdinalIgnoreCase) ? $"{DescribedBy} {value}" : value;
        }

        input.Attributes["class"] = extraClass is null ? cssClass : $"{cssClass} {extraClass}";
        return input;

        void Set(string name, string? value)
        {
            if (value is not null)
            {
                input.Attributes[name] = value;
            }
        }
    }

    /// <summary>A hidden field. A disabled element is not posted, so a read-only choice needs one to keep its value.</summary>
    private protected TagBuilder Hidden(string? value) =>
        Markup.Element("input", ("type", "hidden"), ("name", FieldName), ("value", value ?? ""));

    /// <summary>
    /// Tells model binding that the browser posts this field in the invariant format, as it does for dates and times, and not
    /// in the culture of the request.
    /// </summary>
    private protected TagBuilder? InvariantMarker() =>
        FieldName is null || Disabled ? null : Markup.Element("input", ("type", "hidden"), ("name", "__Invariant"), ("value", FieldName));

    private protected static string? Number(decimal? value) => value?.ToString(CultureInfo.InvariantCulture);

    private TagBuilder CreateDescription()
    {
        var errors = Markup.Element("div", ("class", "vui-errors"), ("aria-live", "polite"));
        foreach (var error in Errors)
        {
            errors.With(Markup.Message(error, SubhuSeverity.Error));
        }

        return Markup.Element("div", ("id", DescriptionId), ("class", "vui-description")).With(
            errors,
            string.IsNullOrEmpty(HelpText) ? null : Markup.Element("div", ("class", "vui-help")).WithText(HelpText));
    }

    private static string? AttributeText(object? value)
    {
        switch (value)
        {
            case null:
                return "";
            case string text:
                return text;
            case HtmlString html:
                // Text in a view is already encoded. TagBuilder encodes again, so decode it first.
                return System.Net.WebUtility.HtmlDecode(html.Value);
            case IHtmlContent content:
                using (var writer = new StringWriter(CultureInfo.InvariantCulture))
                {
                    content.WriteTo(writer, HtmlEncoder.Default);
                    return System.Net.WebUtility.HtmlDecode(writer.ToString());
                }

            default:
                return Convert.ToString(value, CultureInfo.InvariantCulture);
        }
    }
}
