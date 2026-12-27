using System.ComponentModel;
using DevExpress.XtraEditors;
using Subhu.UI.WinForms.Behaviors;

namespace Subhu.UI.WinForms.Controls;

/// <summary>A check box, or a radio button when <c>Properties.CheckStyle</c> says so.</summary>
[ToolboxItem(true)]
[Description("A check box or radio button.")]
public class SubhuCheckEdit : CheckEdit
{
    /// <summary>Creates the editor.</summary>
    public SubhuCheckEdit() => EditorDefaults.Attach(this, tintOnFocus: false);
}
