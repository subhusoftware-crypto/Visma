using System.ComponentModel;

namespace Subhu.UI.WinForms;

/// <summary>Data of an event about one row of a <see cref="SubhuDataGrid"/>.</summary>
/// <param name="item">The row.</param>
public class SubhuGridRowEventArgs(object item) : EventArgs
{
    /// <summary>The row: the object in the list, or a <see cref="System.Data.DataRowView"/> of a table.</summary>
    public object Item { get; } = item;
}

/// <summary>Data of <see cref="SubhuDataGrid.RowDeleting"/>.</summary>
/// <param name="item">The row.</param>
public class SubhuGridRowDeletingEventArgs(object item) : CancelEventArgs
{
    /// <summary>The row that will be removed.</summary>
    public object Item { get; } = item;

    /// <summary>Whether the user is asked first. Clear it when the application asks its own question.</summary>
    public bool AskUser { get; set; } = true;
}

/// <summary>Data of <see cref="SubhuDataGrid.CellValueChanged"/>.</summary>
/// <param name="item">The row.</param>
/// <param name="column">The column.</param>
/// <param name="oldValue">The value before the change.</param>
/// <param name="pickedItem">The row picked in a lookup column.</param>
public class SubhuGridCellEventArgs(object item, SubhuGridColumn column, object? oldValue, object? pickedItem) : SubhuGridRowEventArgs(item)
{
    /// <summary>The column.</summary>
    public SubhuGridColumn Column { get; } = column;

    /// <summary>The value before the change.</summary>
    public object? OldValue { get; } = oldValue;

    /// <summary>The row that the user picked in a lookup column, for example to copy its price. Otherwise <see langword="null"/>.</summary>
    public object? PickedItem { get; } = pickedItem;
}

/// <summary>Data of <see cref="SubhuDataGrid.ValidatingRow"/>.</summary>
/// <param name="item">The row.</param>
public class SubhuGridValidatingEventArgs(object item) : SubhuGridRowEventArgs(item)
{
    internal Dictionary<SubhuGridColumn, string> Errors { get; } = [];

    /// <summary>Marks a cell as wrong. The errors of an earlier check are already gone.</summary>
    /// <param name="column">The column.</param>
    /// <param name="message">What the user must correct.</param>
    public void SetError(SubhuGridColumn column, string message)
    {
        ArgumentNullException.ThrowIfNull(column);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        Errors[column] = message;
    }
}
