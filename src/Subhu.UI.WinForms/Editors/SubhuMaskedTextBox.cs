using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace Subhu.UI.WinForms;

/// <summary>
/// A text editor with a fixed input pattern. <see cref="Mask"/> uses the mask language of
/// <see cref="MaskedTextProvider"/>, as the Blazor editor does.
/// </summary>
[ToolboxItem(true)]
[DefaultProperty(nameof(Mask))]
[Description("A text editor with a fixed input pattern.")]
public class SubhuMaskedTextBox : SubhuFieldBase
{
    private readonly MaskedTextBox _inner;

    /// <summary>Creates the editor.</summary>
    public SubhuMaskedTextBox()
        : this(new MaskedTextBox())
    {
    }

    private SubhuMaskedTextBox(MaskedTextBox inner)
        : base(inner)
    {
        _inner = inner;
        inner.TextChanged += (_, _) => SetInputError(null);
    }

    /// <summary>The input pattern, for example <c>00/00/0000</c>.</summary>
    [DefaultValue("")]
    [Localizable(true)]
    [Category("Behavior")]
    [Description("The input pattern, for example 00/00/0000.")]
    [AllowNull]
    public string Mask
    {
        get => _inner.Mask;
        set => _inner.Mask = value;
    }

    /// <summary>The character shown for positions that are not filled.</summary>
    [DefaultValue('_')]
    [Category("Appearance")]
    [Description("The character shown for positions that are not filled.")]
    public char PromptChar
    {
        get => _inner.PromptChar;
        set => _inner.PromptChar = value;
    }

    /// <summary>Whether every required position is filled.</summary>
    [Browsable(false)]
    public bool IsComplete => _inner.MaskCompleted;

    /// <summary>The typed characters without the fixed characters of the mask.</summary>
    [Browsable(false)]
    public string UnmaskedText
    {
        get
        {
            var previous = _inner.TextMaskFormat;
            _inner.TextMaskFormat = MaskFormat.ExcludePromptAndLiterals;
            var text = _inner.Text;
            _inner.TextMaskFormat = previous;
            return text;
        }
    }

    /// <inheritdoc/>
    protected override void OnValidating(CancelEventArgs e)
    {
        CheckInput();
        base.OnValidating(e);
    }

    private protected override bool HasValue =>
        _inner.MaskedTextProvider is { } provider ? provider.AssignedEditPositionCount > 0 : base.HasValue;

    private protected override void CheckInput() =>
        SetInputError(!HasValue || IsComplete ? null : SubhuText.Get(SubhuTextKey.IncompleteInput));
}
