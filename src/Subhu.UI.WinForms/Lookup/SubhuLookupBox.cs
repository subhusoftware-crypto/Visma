using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>
/// An editor for a row of a long list, such as a customer or an account. F1 or the button opens a search window. Enter picks the
/// row that matches the typed text, or opens the window when there is not exactly one.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(SelectionChanged))]
[Description("An editor for a row of a long list, with a search window on F1.")]
public class SubhuLookupBox : SubhuTextBoxBase
{
    internal const int MaximumRows = 200;

    private readonly CancellationTokenSource _disposal = new();
    private bool _updatingText;
    private bool _isUnresolved;
    private bool _isResolving;
    private bool _isOpen;

    /// <summary>Raised when <see cref="SelectedKey"/> changes.</summary>
    [Category("Property Changed")]
    [Description("Raised when the selected row changes.")]
    public event EventHandler? SelectionChanged;

    /// <summary>Raised when a search fails. The user sees a general message; use this event to log the error.</summary>
    [Category("Action")]
    [Description("Raised when a search fails.")]
    public event EventHandler<ErrorEventArgs>? SearchFailed;

    /// <summary>Finds the rows. Without it, F1 does nothing.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public SubhuLookupSource? Source { get; set; }

    /// <summary>The key of the selected row, or <see langword="null"/>. Typing in the editor clears it.</summary>
    [Browsable(false)]
    public object? SelectedKey { get; private set; }

    /// <summary>The row that the user picked, or <see langword="null"/>, also after <see cref="SetSelection"/>.</summary>
    [Browsable(false)]
    public object? SelectedItem { get; private set; }

    /// <summary>Whether a typed text without a selected row is valid, for example the name of a cash customer.</summary>
    [DefaultValue(false)]
    [Category("Behavior")]
    [Description("Whether a typed text without a selected row is valid.")]
    public bool AllowFreeText { get; set; }

    /// <summary>The text of the selected row, or the typed text. Setting it clears the selection: see <see cref="SetSelection"/>.</summary>
    [AllowNull]
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public override string Text
    {
        get => base.Text;
        set => base.Text = value;
    }

    /// <summary>Whether Enter must first find the row for the typed text.</summary>
    internal bool IsUnresolved => _isUnresolved && !AllowFreeText && !ReadOnly && Source is not null;

    private protected override int ButtonCount => 1;

    private protected override bool HasValue => SelectedKey is not null || (AllowFreeText && base.HasValue);

    /// <summary>Selects a row without a search, for example of a saved record.</summary>
    /// <param name="key">The key of the row, or <see langword="null"/> for no selection.</param>
    /// <param name="text">The text to show.</param>
    public void SetSelection(object? key, string? text) => Select(key, item: null, text ?? string.Empty);

    /// <summary>Clears the selection and the text.</summary>
    public void ClearSelection() => Select(key: null, item: null, string.Empty);

    /// <summary>Opens the search window and waits until the user closes it.</summary>
    /// <returns>Whether the user picked a row.</returns>
    public bool OpenLookup()
    {
        // The guard is for F1 that is held down.
        if (Source is not { } source || ReadOnly || !Enabled || _isOpen)
        {
            return false;
        }

        _isOpen = true;
        try
        {
            using var dialog = new LookupDialog(this, source, _isUnresolved ? Text.Trim() : string.Empty, OnSearchFailed);
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.SelectedRow is not { } row)
            {
                return false;
            }

            Select(row);
            SelectAll();
            return true;
        }
        finally
        {
            _isOpen = false;
        }
    }

    /// <summary>Raises <see cref="SelectionChanged"/>.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnSelectionChanged(EventArgs e) => SelectionChanged?.Invoke(this, e);

    /// <inheritdoc/>
    protected override void OnTextChanged(EventArgs e)
    {
        if (!_updatingText)
        {
            _isUnresolved = Text.Trim().Length > 0;
            SetInputError(null);
            SetKey(key: null, item: null);
        }

        base.OnTextChanged(e);
    }

    /// <inheritdoc/>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        // Here and not in OnKeyDown, because a form with KeyPreview can take the key first.
        if (keyData == Keys.F1 && Source is not null)
        {
            OpenLookup();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <inheritdoc/>
    protected override bool ProcessDialogKey(Keys keyData)
    {
        if (keyData == Keys.Enter && _isUnresolved && !AllowFreeText && !ReadOnly && Source is { } source)
        {
            _ = ResolveAsync(source);
            return true;
        }

        return base.ProcessDialogKey(keyData);
    }

    /// <inheritdoc/>
    protected override void OnValidating(CancelEventArgs e)
    {
        CheckInput();
        base.OnValidating(e);
    }

    private protected override void CheckInput() =>
        SetInputError(_isUnresolved && !AllowFreeText ? SubhuText.Get(SubhuTextKey.ChooseFromList) : null);

    private protected override void PaintButton(Graphics graphics, int index, Rectangle area, Color color) =>
        Painter.Magnifier(graphics, area, color, this.Scale());

    private protected override void OnButtonClick(int index) => OpenLookup();

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing && !_disposal.IsCancellationRequested)
        {
            _disposal.Cancel();
            _disposal.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>Goes on after the user picked a row with Enter.</summary>
    private protected virtual void OnAccepted() => EnterNavigation.TryMove(this, Keys.Enter);

    /// <summary>Picks the row for the typed text. It handles all errors, so that callers need not wait for it.</summary>
    private async Task ResolveAsync(SubhuLookupSource source)
    {
        if (_isResolving)
        {
            return;
        }

        _isResolving = true;
        var typed = Text;
        var token = _disposal.Token;
        IReadOnlyList<LookupRow> rows;
        try
        {
            rows = await source.SearchAsync(typed.Trim(), MaximumRows, token);
        }
        catch (Exception exception)
        {
            if (!token.IsCancellationRequested)
            {
                SetInputError(SubhuText.Get(SubhuTextKey.SearchFailed));
                OnSearchFailed(exception);
            }

            return;
        }
        finally
        {
            _isResolving = false;
        }

        // The user can go on typing, or leave, while a slow search runs.
        if (token.IsCancellationRequested || Text != typed || !_isUnresolved)
        {
            return;
        }

        var exact = rows.Where(row => string.Equals(row.Text, typed.Trim(), StringComparison.CurrentCultureIgnoreCase)).Take(2).ToArray();
        var match = rows.Count == 1 ? rows[0] : exact.Length == 1 ? exact[0] : null;
        if (match is not null)
        {
            Select(match);
        }

        if (IsEntered && (match is not null || OpenLookup()))
        {
            OnAccepted();
        }
    }

    private void OnSearchFailed(Exception exception) => SearchFailed?.Invoke(this, new ErrorEventArgs(exception));

    private void Select(LookupRow row) => Select(row.Key, row.Item, row.Text);

    private void Select(object? key, object? item, string text)
    {
        _isUnresolved = false;
        SetInputError(null);
        _updatingText = true;
        try
        {
            base.Text = text;
        }
        finally
        {
            _updatingText = false;
        }

        SetKey(key, item);
    }

    private void SetKey(object? key, object? item)
    {
        SelectedItem = item;
        if (!Equals(SelectedKey, key))
        {
            SelectedKey = key;
            if (key is not null)
            {
                ClearRequiredError();
            }

            OnSelectionChanged(EventArgs.Empty);
        }
    }
}
