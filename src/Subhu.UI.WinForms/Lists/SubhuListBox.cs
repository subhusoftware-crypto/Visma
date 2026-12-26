using System.ComponentModel;
using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>A list of items with single or multiple selection and data binding.</summary>
[ToolboxItem(true)]
[Description("A list of items with single or multiple selection.")]
public class SubhuListBox : ListBox
{
    /// <summary>Creates the list.</summary>
    public SubhuListBox()
    {
        base.DrawMode = DrawMode.OwnerDrawFixed;
        BorderStyle = BorderStyle.FixedSingle;
        IntegralHeight = false;
        ThemeSubscription.Attach(this, ApplyTheme);
    }

    /// <summary>The list paints its own items, so this property cannot be changed.</summary>
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public override DrawMode DrawMode
    {
        get => base.DrawMode;
        set
        {
        }
    }

    /// <summary>The row height follows the font and density.</summary>
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public override int ItemHeight
    {
        get => base.ItemHeight;
        set => base.ItemHeight = value;
    }

    /// <summary>Whether the list hides rows that fit only partly.</summary>
    [DefaultValue(false)]
    public new bool IntegralHeight
    {
        get => base.IntegralHeight;
        set => base.IntegralHeight = value;
    }

    /// <inheritdoc/>
    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        ApplyTheme();
    }

    /// <inheritdoc/>
    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index >= 0)
        {
            ItemPainter.Paint(this, e, GetItemText(Items[e.Index]));
        }

        base.OnDrawItem(e);
    }

    private void ApplyTheme()
    {
        BackColor = ThemeColors.Surface;
        ForeColor = ThemeColors.Text;
        base.ItemHeight = ItemPainter.RowHeight(this);
        Invalidate();
    }
}
