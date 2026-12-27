using System.ComponentModel;
using System.Globalization;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Subhu.UI.WinForms.Behaviors;

namespace Subhu.UI.WinForms.Controls;

/// <summary>A combo box for short lists. Space opens the list when the user cannot type in the editor.</summary>
[ToolboxItem(true)]
[Description("A combo box for short lists.")]
public class SubhuComboBoxEdit : ComboBoxEdit
{
    /// <summary>Creates the editor.</summary>
    public SubhuComboBoxEdit()
    {
        EditorDefaults.Attach(this);
        if (SubhuUI.IsInitialized)
        {
            Properties.DropDownRows = 10;
            // A second click on the closed editor must not change the value.
            Properties.CycleOnDblClick = false;
        }
    }

    /// <summary>
    /// The <see cref="SubhuComboItem.Value"/> of the selected row, or the row itself when it is another object. Setting a value
    /// that is not in the list clears the selection. Numbers of different types and texts in different case are equal.
    /// </summary>
    [Bindable(true)]
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? SelectedValue
    {
        get => ValueOf(SelectedItem);
        set => SelectedIndex = IndexOfValue(value);
    }

    /// <summary>Replaces the rows and clears the selection.</summary>
    /// <typeparam name="T">The type of the source objects.</typeparam>
    /// <param name="source">The source objects, one for each row.</param>
    /// <param name="text">Returns the text of a row.</param>
    /// <param name="value">Returns the value of a row.</param>
    public void SetItems<T>(IEnumerable<T> source, Func<T, string> text, Func<T, object?> value)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(value);

        // Read the source first: when it throws, the old rows stay.
        object[] rows = [.. source.Select(item => new SubhuComboItem(text(item), value(item)))];
        Properties.Items.BeginUpdate();
        try
        {
            Properties.Items.Clear();
            Properties.Items.AddRange(rows);
        }
        finally
        {
            Properties.Items.EndUpdate();
        }

        EditValue = null;
    }

    /// <inheritdoc/>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        // Here and not in OnKeyDown, because a form with KeyPreview can take the key first.
        if (keyData == Keys.Space && Properties.TextEditStyle == TextEditStyles.DisableTextEditor && !ReadOnly && Enabled)
        {
            if (IsPopupOpen)
            {
                ClosePopup();
            }
            else
            {
                ShowPopup();
            }

            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    private static object? ValueOf(object? row) => row is SubhuComboItem item ? item.Value : row;

    private int IndexOfValue(object? value)
    {
        if (value is null or DBNull)
        {
            return -1;
        }

        var wanted = Convert.ToString(value, CultureInfo.InvariantCulture);
        for (var index = 0; index < Properties.Items.Count; index++)
        {
            var candidate = ValueOf(Properties.Items[index]);
            if (candidate is not null && (Equals(candidate, value) || string.Equals(
                Convert.ToString(candidate, CultureInfo.InvariantCulture), wanted, StringComparison.OrdinalIgnoreCase)))
            {
                return index;
            }
        }

        return -1;
    }
}
