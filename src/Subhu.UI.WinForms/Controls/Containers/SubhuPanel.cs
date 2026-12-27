using System.ComponentModel;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace Subhu.UI.WinForms.Controls;

/// <summary>A panel for layout. It has the color of the skin and no border until you set <c>BorderStyle</c>.</summary>
[ToolboxItem(true)]
[Description("A panel without a border.")]
public class SubhuPanel : PanelControl
{
    /// <inheritdoc/>
    protected override BorderStyles DefaultBorderStyle => BorderStyles.NoBorder;
}
