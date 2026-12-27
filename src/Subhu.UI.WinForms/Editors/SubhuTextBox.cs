using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>Members shared by the editors that contain a native <see cref="TextBox"/>.</summary>
[ToolboxItem(false)]
public abstract class SubhuTextBoxBase : SubhuFieldBase
{
    private protected SubhuTextBoxBase()
        : this(new HintTextBox())
    {
    }

    private SubhuTextBoxBase(TextBox inner)
        : base(inner) => Inner = inner;

    /// <summary>The hint shown until something is typed. It does not replace a label.</summary>
    [DefaultValue("")]
    [Localizable(true)]
    [Category("Appearance")]
    [Description("The hint shown until something is typed.")]
    [AllowNull]
    public string PlaceholderText
    {
        get => Inner.PlaceholderText;
        set => Inner.PlaceholderText = value;
    }

    private protected TextBox Inner { get; }

    private protected bool UsesEntryShortcuts { get; set; }

    internal void MoveToEnd() => Inner.Select(Inner.TextLength, 0);

    /// <inheritdoc/>
    protected override void OnEnter(EventArgs e)
    {
        base.OnEnter(e);
        if (UsesEntryShortcuts)
        {
            SelectAll();
        }
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!UsesEntryShortcuts || !EntryShortcutKeys.HandleKeyDown(Inner, e))
        {
            base.OnKeyDown(e);
        }
    }

    /// <inheritdoc/>
    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        if (UsesEntryShortcuts)
        {
            EntryShortcutKeys.HandleKeyPress(Inner, e);
        }

        base.OnKeyPress(e);
    }
}

/// <summary>A single-line text editor.</summary>
[ToolboxItem(true)]
[Description("A single-line text editor with validation and theme support.")]
public class SubhuTextBox : SubhuTextBoxBase
{
    /// <summary>The largest number of characters the user can type.</summary>
    [DefaultValue(32767)]
    [Category("Behavior")]
    [Description("The largest number of characters the user can type.")]
    public int MaxLength
    {
        get => Inner.MaxLength;
        set => Inner.MaxLength = value;
    }

    /// <summary>Whether typed characters change to upper or lower case.</summary>
    [DefaultValue(CharacterCasing.Normal)]
    [Category("Behavior")]
    [Description("Whether typed characters change to upper or lower case.")]
    public CharacterCasing CharacterCasing
    {
        get => Inner.CharacterCasing;
        set => Inner.CharacterCasing = value;
    }

    /// <summary>The horizontal alignment of the text.</summary>
    [DefaultValue(HorizontalAlignment.Left)]
    [Category("Appearance")]
    [Description("The horizontal alignment of the text.")]
    public HorizontalAlignment TextAlign
    {
        get => Inner.TextAlign;
        set => Inner.TextAlign = value;
    }

    /// <summary>
    /// Whether Ctrl+U, Ctrl+L and Ctrl+P change the text to upper, lower and title case. The text is also selected on entry,
    /// and the user cannot type a space as the first character.
    /// </summary>
    [DefaultValue(false)]
    [Category("Behavior")]
    [Description("Ctrl+U, Ctrl+L and Ctrl+P change the case. The text is selected on entry and cannot start with a space.")]
    public bool EntryShortcuts
    {
        get => UsesEntryShortcuts;
        set => UsesEntryShortcuts = value;
    }
}

/// <summary>A text editor with several lines.</summary>
[ToolboxItem(true)]
[Description("A text editor with several lines.")]
public class SubhuTextArea : SubhuTextBoxBase
{
    /// <summary>Creates the editor.</summary>
    public SubhuTextArea()
    {
        Inner.Multiline = true;
        Inner.AcceptsReturn = true;
        Inner.ScrollBars = ScrollBars.Vertical;
        Height = 80;
    }

    /// <summary>The largest number of characters the user can type.</summary>
    [DefaultValue(32767)]
    [Category("Behavior")]
    [Description("The largest number of characters the user can type.")]
    public int MaxLength
    {
        get => Inner.MaxLength;
        set => Inner.MaxLength = value;
    }

    /// <summary>
    /// Whether Enter starts a new line. When <see langword="false"/>, Enter activates the form's accept button
    /// and Ctrl+Enter starts a new line.
    /// </summary>
    [DefaultValue(true)]
    [Category("Behavior")]
    [Description("Whether Enter starts a new line instead of activating the form's accept button.")]
    public bool AcceptsReturn
    {
        get => Inner.AcceptsReturn;
        set => Inner.AcceptsReturn = value;
    }

    /// <summary>
    /// Whether Ctrl+U, Ctrl+L and Ctrl+P change the text to upper, lower and title case. The text is also selected on entry,
    /// and the user cannot type a space as the first character.
    /// </summary>
    [DefaultValue(false)]
    [Category("Behavior")]
    [Description("Ctrl+U, Ctrl+L and Ctrl+P change the case. The text is selected on entry and cannot start with a space.")]
    public bool EntryShortcuts
    {
        get => UsesEntryShortcuts;
        set => UsesEntryShortcuts = value;
    }

    /// <inheritdoc/>
    protected override Size DefaultSize => new(200, 80);

    private protected override bool HasFreeHeight => true;
}
