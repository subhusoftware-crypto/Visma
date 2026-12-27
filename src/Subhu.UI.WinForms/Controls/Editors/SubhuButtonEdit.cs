using System.ComponentModel;
using DevExpress.XtraEditors;
using Subhu.UI.WinForms.Behaviors;

namespace Subhu.UI.WinForms.Controls;

/// <summary>A text editor with buttons inside, for example to choose a file.</summary>
[ToolboxItem(true)]
[Description("A text editor with buttons inside.")]
public class SubhuButtonEdit : ButtonEdit
{
    /// <summary>Creates the editor.</summary>
    public SubhuButtonEdit() => EditorDefaults.Attach(this);
}
