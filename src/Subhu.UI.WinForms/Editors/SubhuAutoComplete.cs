using System.ComponentModel;
using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>
/// A text editor that suggests matching texts while the user types. The user can also enter other text.
/// </summary>
[ToolboxItem(true)]
[Description("A text editor that suggests matching texts while the user types.")]
public class SubhuAutoComplete : SubhuTextBoxBase
{
    private const int VisibleRows = 8;

    private IReadOnlyList<string> _suggestions = [];
    private ToolStripDropDown? _popup;
    private SubhuListBox? _list;
    private bool _accepting;

    /// <summary>Raised when the user picks a suggestion.</summary>
    [Category("Action")]
    [Description("Raised when the user picks a suggestion.")]
    public event EventHandler? SuggestionAccepted;

    /// <summary>The texts to suggest.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<string> Suggestions
    {
        get => _suggestions;
        set => _suggestions = value ?? [];
    }

    /// <summary>How suggestions are compared with the typed text.</summary>
    [DefaultValue(SubhuFilterMode.Contains)]
    [Category("Behavior")]
    [Description("How suggestions are compared with the typed text.")]
    public SubhuFilterMode FilterMode { get; set; }

    /// <summary>The number of characters to type before suggestions appear.</summary>
    [DefaultValue(1)]
    [Category("Behavior")]
    [Description("The number of characters to type before suggestions appear.")]
    public int MinimumLength { get; set; } = 1;

    /// <summary>The largest number of suggestions shown.</summary>
    [DefaultValue(50)]
    [Category("Behavior")]
    [Description("The largest number of suggestions shown.")]
    public int MaximumSuggestions { get; set; } = 50;

    private bool IsOpen => _popup is { Visible: true };

    /// <inheritdoc/>
    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        if (!_accepting && Inner.Focused)
        {
            ShowMatches(Text.Length >= MinimumLength);
        }
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!ReadOnly && e.KeyCode is Keys.Down or Keys.Up)
        {
            if (IsOpen)
            {
                MoveSelection(e.KeyCode == Keys.Down ? 1 : -1);
            }
            else if (e.KeyCode == Keys.Down)
            {
                ShowMatches(show: true);
            }

            e.Handled = true;
            return;
        }

        base.OnKeyDown(e);
    }

    /// <inheritdoc/>
    protected override bool ProcessDialogKey(Keys keyData)
    {
        // Handled here so that an open list takes Enter and Escape before the form's buttons do.
        if (IsOpen)
        {
            if (keyData == Keys.Escape)
            {
                _popup!.Close();
                return true;
            }

            if (keyData == Keys.Enter && _list!.SelectedItem is string selected)
            {
                Accept(selected);
                return true;
            }
        }

        return base.ProcessDialogKey(keyData);
    }

    /// <inheritdoc/>
    protected override void OnLeave(EventArgs e)
    {
        _popup?.Close();
        base.OnLeave(e);
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _popup?.Dispose();
        }

        base.Dispose(disposing);
    }

    private void ShowMatches(bool show)
    {
        var matches = show && !ReadOnly
            ? _suggestions.Where(item => SubhuFilter.IsMatch(item, Text, FilterMode)).Take(MaximumSuggestions).ToArray()
            : [];

        if (matches.Length == 0)
        {
            _popup?.Close();
            return;
        }

        var (popup, list) = GetPopup();
        list.BeginUpdate();
        list.Items.Clear();
        list.Items.AddRange(matches);
        list.EndUpdate();
        list.Font = Font;

        var size = new Size(Width - 2, list.ItemHeight * Math.Min(matches.Length, VisibleRows) + 2);
        list.MinimumSize = size;
        list.Size = size;
        popup.Items[0].Size = size;

        if (!popup.Visible)
        {
            popup.Show(this, new Point(0, Height));
        }
    }

    private void MoveSelection(int offset)
    {
        _list!.SelectedIndex = Math.Clamp(_list.SelectedIndex + offset, 0, _list.Items.Count - 1);
        Inner.Announce((string)_list.SelectedItem!);
    }

    private void Accept(string text)
    {
        _accepting = true;
        Text = text;
        _accepting = false;
        Inner.SelectionStart = text.Length;
        _popup?.Close();
        SuggestionAccepted?.Invoke(this, EventArgs.Empty);
    }

    private (ToolStripDropDown Popup, SubhuListBox List) GetPopup()
    {
        if (_popup is not null && _list is not null)
        {
            return (_popup, _list);
        }

        _list = new SubhuListBox { TabStop = false };
        _list.MouseMove += (_, e) =>
        {
            var index = _list.IndexFromPoint(e.Location);
            if (index >= 0)
            {
                _list.SelectedIndex = index;
            }
        };
        _list.MouseUp += (_, e) =>
        {
            if (_list.IndexFromPoint(e.Location) is >= 0 and var index)
            {
                Accept((string)_list.Items[index]);
                Inner.Focus();
            }
        };

        // AutoClose would close the list on every key and take the keyboard from the editor.
        _popup = new ToolStripDropDown { AutoClose = false, Padding = Padding.Empty };
        _popup.Items.Add(new ToolStripControlHost(_list) { AutoSize = false, Margin = Padding.Empty, Padding = Padding.Empty });
        return (_popup, _list);
    }
}
