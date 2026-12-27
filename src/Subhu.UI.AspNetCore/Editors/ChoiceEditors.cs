using System.Collections;
using System.Globalization;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Subhu.UI.AspNetCore.Infrastructure;

namespace Subhu.UI.AspNetCore;

/// <summary>The base of editors that choose from items.</summary>
public abstract class SubhuChoiceTagHelper : SubhuEditorTagHelper
{
    private protected SubhuChoiceTagHelper()
    {
    }

    /// <summary>
    /// The items to choose from, for example a <see cref="SelectList"/> or <c>Html.GetEnumSelectList&lt;T&gt;()</c>. The model
    /// decides which item is selected. <see cref="SelectListItem.Selected"/> counts only when there is no model value.
    /// </summary>
    public IEnumerable<SelectListItem> Items { get; set; } = [];

    /// <summary>The values that are selected, as texts.</summary>
    private protected IReadOnlySet<string> SelectedValues()
    {
        var selected = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (Entry is { RawValue: { } raw })
        {
            foreach (var text in raw as IEnumerable<string> ?? [Convert.ToString(raw, CultureInfo.InvariantCulture) ?? ""])
            {
                selected.Add(text);
            }

            return selected;
        }

        switch (ModelValue)
        {
            case null:
                foreach (var item in Items.Where(item => item.Selected))
                {
                    selected.Add(item.Value ?? item.Text);
                }

                break;
            case string text:
                selected.Add(text);
                break;
            case IEnumerable values:
                foreach (var value in values)
                {
                    Add(value);
                }

                break;
            case var value:
                Add(value);
                break;
        }

        return selected;

        void Add(object? value)
        {
            selected.Add(Convert.ToString(value, CultureInfo.InvariantCulture) ?? "");
            if (value is Enum)
            {
                // Html.GetEnumSelectList uses numbers, other lists often use names.
                selected.Add(((Enum)value).ToString("D"));
            }
        }
    }

    private protected IHtmlContent CreateSelect(TagBuilder select, string cssClass, string? emptyText, IReadOnlyDictionary<string, string?> extra, string? extraClass)
    {
        var selected = SelectedValues();
        if (emptyText is not null)
        {
            select.With(Markup.Element("option", ("value", "")).WithText(emptyText));
        }

        foreach (var item in Items)
        {
            var value = item.Value ?? item.Text;
            select.With(Markup.Element(
                "option",
                ("value", value),
                ("selected", Markup.Flag(selected.Contains(value))),
                ("disabled", Markup.Flag(item.Disabled || item.Group?.Disabled == true))).WithText(item.Text));
        }

        // A list has no read-only state in HTML.
        var content = new HtmlContentBuilder().AppendHtml(Complete(select, cssClass, extra, extraClass, hasReadOnly: false));
        if (ReadOnly && !Disabled && FieldName is not null)
        {
            foreach (var item in Items.Where(item => selected.Contains(item.Value ?? item.Text)))
            {
                content.AppendHtml(Hidden(item.Value ?? item.Text));
            }
        }

        return content;
    }
}

/// <summary>
/// A list that opens below the editor. The user can type to find an item. Without JavaScript it is a normal list of the browser.
/// </summary>
[HtmlTargetElement("subhu-combo-box", TagStructure = TagStructure.NormalOrSelfClosing)]
public class SubhuComboBoxTagHelper : SubhuChoiceTagHelper
{
    /// <summary>The hint shown while nothing is selected. It does not replace a label.</summary>
    public string? Placeholder { get; set; }

    /// <summary>How items are compared with the typed text.</summary>
    public SubhuFilterMode FilterMode { get; set; }

    /// <summary>The largest number of rows shown at once. The user types to reach the other items.</summary>
    public int MaximumRows { get; set; } = 100;

    private protected override IHtmlContent CreateEditor(IReadOnlyDictionary<string, string?> extraAttributes, string? extraClass)
    {
        var select = Markup.Element(
            "select",
            ("data-vui-combobox", Placeholder ?? ""),
            ("data-vui-readonly", Markup.Flag(ReadOnly)),
            ("data-vui-filter", Markup.CssName(FilterMode)),
            ("data-vui-maximum-rows", MaximumRows.ToString(CultureInfo.InvariantCulture)));
        return Markup.Element("span", ("class", "vui-group")).With(CreateSelect(select, "vui-input", Placeholder ?? "", extraAttributes, extraClass));
    }
}

/// <summary>A list that is always open. It allows several choices when the property is a collection.</summary>
[HtmlTargetElement("subhu-list-box", TagStructure = TagStructure.NormalOrSelfClosing)]
public class SubhuListBoxTagHelper : SubhuChoiceTagHelper
{
    /// <summary>The number of visible rows.</summary>
    public int Rows { get; set; } = 6;

    private protected override IHtmlContent CreateEditor(IReadOnlyDictionary<string, string?> extraAttributes, string? extraClass)
    {
        var rows = Math.Max(2, Rows).ToString(CultureInfo.InvariantCulture);
        var select = Markup.Element(
            "select",
            ("size", rows),
            ("style", "--vui-rows:" + rows),
            ("multiple", Markup.Flag(For?.Metadata.IsEnumerableType == true)));
        return CreateSelect(select, "vui-listbox", emptyText: null, extraAttributes, extraClass);
    }
}

/// <summary>A group of radio buttons.</summary>
[HtmlTargetElement("subhu-radio-group", TagStructure = TagStructure.NormalOrSelfClosing)]
public class SubhuRadioGroupTagHelper : SubhuChoiceTagHelper
{
    private protected override bool HasInlineLabel => true;

    private protected override IHtmlContent CreateEditor(IReadOnlyDictionary<string, string?> extraAttributes, string? extraClass)
    {
        var selected = SelectedValues();
        var group = Complete(Markup.Element("fieldset", ("role", "radiogroup")), "vui-radio-group", extraAttributes, extraClass, hasReadOnly: false);
        // The name belongs to the buttons.
        group.Attributes.Remove("name");
        if (!string.IsNullOrEmpty(Caption))
        {
            group.With(Markup.Element("legend", ("class", "vui-label")).WithText(Caption).With(IsRequired ? Markup.RequiredMark(hidden: true) : null));
        }

        foreach (var item in Items)
        {
            var value = item.Value ?? item.Text;
            group.With(Markup.Element("label", ("class", "vui-check")).With(
                Markup.Element(
                    "input",
                    ("type", "radio"),
                    ("class", "vui-radio"),
                    ("name", FieldName ?? InputId),
                    ("value", value),
                    ("checked", Markup.Flag(selected.Contains(value))),
                    ("disabled", Markup.Flag(item.Disabled))),
                Markup.Element("span").WithText(item.Text)));
        }

        return ReadOnly && !Disabled && FieldName is not null
            ? new HtmlContentBuilder().AppendHtml(group).AppendHtml(Hidden(Items.Select(item => item.Value ?? item.Text).FirstOrDefault(selected.Contains)))
            : group;
    }
}
