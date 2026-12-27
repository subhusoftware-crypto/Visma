using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>The menu bar of a form, with the colors of the palette. Add standard <see cref="ToolStripMenuItem"/> items.</summary>
[ToolboxItem(true)]
[Description("The menu bar of a form.")]
public class SubhuMenuStrip : MenuStrip
{
    private Font? _font;

    /// <summary>Creates the menu.</summary>
    public SubhuMenuStrip()
    {
        Renderer = new SubhuToolStripRenderer();
        ThemeSubscription.Attach(this, Invalidate);
    }

    /// <summary>The font of the application, unless another one is set. Standard menus use the font of Windows.</summary>
    [AllowNull]
    public override Font Font
    {
        get => _font ?? DefaultFont;
        set
        {
            _font = value;
            base.Font = value;
        }
    }

    private bool ShouldSerializeFont() => _font is not null;
}
