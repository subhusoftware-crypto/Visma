using System.ComponentModel;

namespace Subhu.UI.WinForms;

/// <summary>The one editing control that the native grid knows. It shows the editor of the current column.</summary>
[ToolboxItem(false)]
internal sealed class GridEditorHost : ContainerControl, IDataGridViewEditingControl
{
    private readonly Dictionary<Type, Control> _editors = [];
    private bool _isLoading;

    public GridEditorHost() => TabStop = false;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Control? Editor { get; private set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DataGridView? EditingControlDataGridView { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public object EditingControlFormattedValue
    {
        get => Editor?.Text ?? string.Empty;
        set
        {
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int EditingControlRowIndex { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool EditingControlValueChanged { get; set; }

    public Cursor EditingPanelCursor => Cursors.Default;

    public bool RepositionEditingControlOnValueChange => false;

    /// <summary>Whether the editor needs a key that otherwise moves in the grid.</summary>
    public bool KeepsKey(Keys keyData) => Editor switch
    {
        SubhuComboBox { DroppedDown: true } => true,
        SubhuComboBox => keyData is Keys.Up or Keys.Down,
        SubhuLookupBox lookup => keyData == Keys.Enter && lookup.IsUnresolved,
        _ => false,
    };

    public void Load(SubhuGridColumn column, object? item, string? wrongText)
    {
        var type = column.GetType();
        if (!_editors.TryGetValue(type, out var editor))
        {
            editor = column.CreateEditor()!;
            editor.Dock = DockStyle.Fill;
            editor.Visible = false;
            _editors.Add(type, editor);
            Controls.Add(editor);
            editor.TextChanged += (_, _) => OnEdited();
            if (editor is SubhuComboBox combo)
            {
                combo.SelectedIndexChanged += (_, _) => OnEdited();
            }
            else if (editor is CellLookupBox lookup)
            {
                lookup.SelectionChanged += (_, _) => OnEdited();
                lookup.Accepted += (_, _) => (EditingControlDataGridView as GridView)?.MoveToNextCell(forward: true);
            }
        }

        _isLoading = true;
        try
        {
            editor.AccessibleName = column.Title;
            column.LoadEditor(editor, item);
        }
        finally
        {
            _isLoading = false;
        }

        if (!ReferenceEquals(Editor, editor))
        {
            var old = Editor;
            Editor = editor;
            editor.Visible = true;
            ActiveControl = editor;
            old?.Hide();
        }

        if (wrongText is not null)
        {
            // Counts as typed again, so that it is checked again.
            editor.Text = wrongText;
        }
    }

    /// <summary>Starts with the character that the user typed in the cell.</summary>
    public void StartWith(char character)
    {
        if (Editor is SubhuComboBox combo)
        {
            var index = combo.FindString(character.ToString());
            if (index >= 0)
            {
                combo.SelectedIndex = index;
            }
        }
        else if (Editor is SubhuTextBoxBase box)
        {
            box.Text = character.ToString();
            box.MoveToEnd();
        }
    }

    public void ApplyCellStyleToEditingControl(DataGridViewCellStyle dataGridViewCellStyle)
    {
    }

    // The grid takes its keys before this question is asked.
    public bool EditingControlWantsInputKey(Keys keyData, bool dataGridViewWantsInputKey) => true;

    public object GetEditingControlFormattedValue(DataGridViewDataErrorContexts context) => EditingControlFormattedValue;

    public void PrepareEditingControlForEdit(bool selectAll)
    {
        if (selectAll && Editor is SubhuFieldBase field)
        {
            field.SelectAll();
        }
    }

    private void OnEdited()
    {
        if (!_isLoading)
        {
            EditingControlValueChanged = true;
            EditingControlDataGridView?.NotifyCurrentCellDirty(true);
        }
    }
}

/// <summary>A cell of the native grid. The grid paints it and gives it its text.</summary>
internal sealed class GridCell : DataGridViewTextBoxCell
{
    public override Type EditType => typeof(GridEditorHost);

    public override void InitializeEditingControl(int rowIndex, object? initialFormattedValue, DataGridViewCellStyle dataGridViewCellStyle)
    {
        base.InitializeEditingControl(rowIndex, initialFormattedValue, dataGridViewCellStyle);
        if (DataGridView is GridView { EditingControl: GridEditorHost host } view)
        {
            view.LoadEditor(host, rowIndex, ColumnIndex);
        }
    }

    // The grid reads the typed value from the editor itself.
    public override object? ParseFormattedValue(
        object? formattedValue,
        DataGridViewCellStyle cellStyle,
        TypeConverter? formattedValueTypeConverter,
        TypeConverter? valueTypeConverter) => formattedValue;
}
