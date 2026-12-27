using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>A menu that opens on a right click or from a button, with the colors of the palette.</summary>
[ToolboxItem(true)]
[Description("A menu that opens on a right click.")]
public class SubhuContextMenuStrip : ContextMenuStrip
{
    private Font? _font;

    /// <summary>Creates the menu.</summary>
    public SubhuContextMenuStrip()
    {
        Renderer = new SubhuToolStripRenderer();
        ThemeSubscription.Attach(this, Invalidate);
    }

    /// <summary>Creates the menu and adds it to a container, as the designer does.</summary>
    /// <param name="container">The container that disposes the menu.</param>
    public SubhuContextMenuStrip(IContainer container)
        : this()
    {
        ArgumentNullException.ThrowIfNull(container);
        container.Add(this);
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
