using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Subhu.UI.AspNetCore.Infrastructure;

internal static class SubhuCss
{
    /// <summary>Adds classes and keeps those written in the view.</summary>
    public static void Add(TagHelperOutput output, string classes)
    {
        foreach (var name in classes.Split(' '))
        {
            output.AddClass(name, HtmlEncoder.Default);
        }
    }

    public static void SetIf(TagHelperOutput output, string name, bool condition, string? value)
    {
        if (condition)
        {
            output.Attributes.SetAttribute(name, value);
        }
    }
}
