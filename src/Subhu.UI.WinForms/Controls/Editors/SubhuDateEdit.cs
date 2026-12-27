using System.ComponentModel;
using DevExpress.XtraEditors;
using Subhu.UI.WinForms.Behaviors;

namespace Subhu.UI.WinForms.Controls;

/// <summary>An editor with a calendar for Gregorian dates.</summary>
[ToolboxItem(true)]
[Description("An editor with a calendar for Gregorian dates.")]
public class SubhuDateEdit : DateEdit
{
    /// <summary>Creates the editor.</summary>
    public SubhuDateEdit() => EditorDefaults.Attach(this);
}
