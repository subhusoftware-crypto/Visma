using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace Subhu.UI.WinForms;

/// <summary>Members shared by the editors that contain a native <see cref="TextBox"/>.</summary>
[ToolboxItem(false)]
public abstract class SubhuTextBoxBase : SubhuFieldBase
{
    private protected SubhuTextBoxBase()
        : this(new TextBox())
    {
    }

    private SubhuTextBoxBase(TextBox inner)
        : base(inner) => Inner = inner;

    /// <summary>The hint shown while the editor is empty. It does not replace a label.</summary>
    [DefaultValue("")]
    [Localizable(true)]
    [Category("Appearance")]
    [Description("The hint shown while the editor is empty.")]
    [AllowNull]
    public string PlaceholderText
    {
        get => Inner.PlaceholderText;
        set => Inner.PlaceholderText = value;
    }

    private protected TextBox Inner { get; }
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

    /// <summary>Whether the text is hidden, for passwords.</summary>
    [DefaultValue(false)]
    [Category("Behavior")]
    [Description("Whether the text is hidden, for passwords.")]
    public bool IsPassword
    {
        get => Inner.UseSystemPasswordChar;
        set => Inner.UseSystemPasswordChar = value;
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

    /// <inheritdoc/>
    protected override Size DefaultSize => new(200, 80);

    private protected override bool HasFreeHeight => true;
}
