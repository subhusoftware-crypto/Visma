namespace Subhu.UI.WinForms.Controls;

/// <summary>A row of a <see cref="SubhuComboBoxEdit"/> that shows a text and stands for a value.</summary>
/// <param name="Text">The text in the list.</param>
/// <param name="Value">The value of the row, for example an ID.</param>
public sealed record SubhuComboItem(string Text, object? Value)
{
    /// <summary>Returns <see cref="Text"/>, which the list shows.</summary>
    public override string ToString() => Text;
}
