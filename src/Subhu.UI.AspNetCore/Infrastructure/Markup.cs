using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Subhu.UI.AspNetCore.Infrastructure;

/// <summary>Builds encoded HTML elements.</summary>
internal static class Markup
{
    /// <summary>Creates an element. Attributes with the value <see langword="null"/> are left out.</summary>
    public static TagBuilder Element(string name, params (string Name, string? Value)[] attributes)
    {
        var tag = new TagBuilder(name);
        foreach (var (key, value) in attributes)
        {
            if (value is not null)
            {
                tag.Attributes[key] = value;
            }
        }

        if (name == "input")
        {
            tag.TagRenderMode = TagRenderMode.SelfClosing;
        }

        return tag;
    }

    /// <summary>Adds plain text, which is encoded.</summary>
    public static TagBuilder WithText(this TagBuilder tag, string? text)
    {
        tag.InnerHtml.Append(text ?? "");
        return tag;
    }

    /// <summary>Adds child content.</summary>
    public static TagBuilder With(this TagBuilder tag, params IHtmlContent?[] children)
    {
        foreach (var child in children)
        {
            if (child is not null)
            {
                tag.InnerHtml.AppendHtml(child);
            }
        }

        return tag;
    }

    /// <summary>The value of a Boolean HTML attribute.</summary>
    public static string? Flag(bool on) => on ? "" : null;

    /// <summary>The value of a Boolean ARIA attribute that is left out when it is false.</summary>
    public static string? AriaTrue(bool on) => on ? "true" : null;

    public static string CssName(Enum value) => value.ToString().ToLowerInvariant();

    public static TagBuilder RequiredMark(bool hidden) => hidden
        ? Element("span", ("class", "vui-required"), ("aria-hidden", "true")).WithText("*")
        : Element("span", ("class", "vui-required"), ("role", "img"), ("aria-label", SubhuText.Get(SubhuTextKey.Required))).WithText("*");

    public static TagBuilder Label(string? id, string? target, string? text, bool required) =>
        Element("label", ("id", id), ("for", target), ("class", "vui-label"))
            .WithText(text)
            .With(required ? RequiredMark(hidden: false) : null);

    /// <summary>The symbol of a severity. The shape differs per severity so that color is not the only cue.</summary>
    public static TagBuilder SeverityIcon(SubhuSeverity severity)
    {
        var (shape, mark) = severity switch
        {
            SubhuSeverity.Warning => ("""<path class="vui-icon-fill" d="M8 1 15.5 15H.5z"/>""", "M8 6v4M8 12.4v.2"),
            SubhuSeverity.Success => (Circle, "m4.8 8.3 2.2 2.2 4.2-4.6"),
            SubhuSeverity.Error => (Circle, "M8 4v4.6M8 11.6v.2"),
            _ => (Circle, "M8 7.4V12M8 4.3v.2"),
        };

        var icon = Element("svg", ("class", "vui-icon vui-icon-" + CssName(severity)), ("viewBox", "0 0 16 16"), ("role", "img"), ("aria-label", SubhuText.ForSeverity(severity)));
        icon.InnerHtml.AppendHtml(shape).AppendHtml($"<path class=\"vui-icon-mark\" d=\"{mark}\"/>");
        return icon;
    }

    public static TagBuilder Message(string text, SubhuSeverity severity) =>
        Element("div", ("class", "vui-message vui-severity-" + CssName(severity)))
            .With(SeverityIcon(severity), Element("span").WithText(text));

    public static TagBuilder CloseButton() =>
        Element("button", ("type", "button"), ("class", "vui-close"), ("data-vui-close", ""), ("aria-label", SubhuText.Get(SubhuTextKey.Close)))
            .With(Element("span", ("aria-hidden", "true")).WithText("×"));

    public static TagBuilder Chevron(bool up = false) =>
        Element("span", ("class", up ? "vui-chevron vui-up" : "vui-chevron"), ("aria-hidden", "true"));

    private const string Circle = """<circle class="vui-icon-fill" cx="8" cy="8" r="7.5"/>""";
}
