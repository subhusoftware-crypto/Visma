using System.ComponentModel;
using System.Text;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Subhu.UI.WinForms.Behaviors;

namespace Subhu.UI.WinForms.Controls;

/// <summary>A password editor with a button that shows and hides the password.</summary>
/// <remarks>
/// A "..." button without a <c>Tag</c> is removed, because every DevExpress button editor starts with one.
/// It uses a mask character and never <c>UseSystemPasswordChar</c>. With that property, early DevExpress 26.1 builds threw
/// <see cref="UnauthorizedAccessException"/> on every key while they notified screen readers. The guard against it stays.
/// </remarks>
[ToolboxItem(true)]
[Description("A password editor with a button that shows and hides the password.")]
public class SubhuPasswordEdit : ButtonEdit
{
    private const char MaskCharacter = '\u25CF';
    // DevExpress replaces the color of shapes with the class "Black" to fit the skin. It does this for fills, not for lines.
    private const string Eye =
        "<path class='Black' fill-rule='evenodd' d='M8 3C4 3 1.5 6.5.5 8 1.5 9.5 4 13 8 13s6.5-3.5 7.5-5C14.5 6.5 12 3 8 3Z" +
        "M8 11.7C5 11.7 3 9.4 2.1 8 3 6.6 5 4.3 8 4.3s5 2.3 5.9 3.7C13 9.4 11 11.7 8 11.7Z'/><circle class='Black' cx='8' cy='8' r='2'/>";

    private const string Slash = "<path class='Black' d='M2.4 14.4 14.4 2.4 13.5 1.5 1.5 13.5Z'/>";

    private static readonly Lazy<SvgImage> ShowGlyph = new(() => CreateGlyph(Eye));
    private static readonly Lazy<SvgImage> HideGlyph = new(() => CreateGlyph(Eye + Slash));

    private EditorButton? _toggle;
    private bool _passwordVisible;

    /// <summary>Creates the editor.</summary>
    public SubhuPasswordEdit()
    {
        EditorDefaults.Attach(this);
        ButtonClick += OnButtonClick;
        ApplyMask();
    }

    /// <summary>Whether the password is readable.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool PasswordVisible
    {
        get => _passwordVisible;
        set
        {
            _passwordVisible = value;
            ApplyMask();
        }
    }

    /// <inheritdoc/>
    protected override void OnHandleCreated(EventArgs e)
    {
        // Not in the constructor: the designer would save the button and add it again each time the form is loaded.
        if (_toggle is null && !DesignMode)
        {
            // DevExpress adds a "..." button by default, and the designer saves another one. They have no meaning here.
            for (var index = Properties.Buttons.Count - 1; index >= 0; index--)
            {
                if (Properties.Buttons[index] is { Kind: ButtonPredefines.Ellipsis, Tag: null })
                {
                    Properties.Buttons.RemoveAt(index);
                }
            }

            _toggle = new EditorButton(ButtonPredefines.Glyph);
            _toggle.ImageOptions.SvgImageSize = new Size(16, 16);
            Properties.Buttons.Add(_toggle);
            ApplyMask();
        }

        base.OnHandleCreated(e);
    }

    /// <inheritdoc/>
    protected override void OnEditValueChanged()
    {
        try
        {
            base.OnEditValueChanged();
        }
        catch (UnauthorizedAccessException)
        {
            // The value is already set. Only the message to the screen reader failed. See the remarks of this class.
        }
    }

    /// <inheritdoc/>
    protected override void OnTextChanged(EventArgs e)
    {
        try
        {
            base.OnTextChanged(e);
        }
        catch (UnauthorizedAccessException)
        {
            // As above.
        }
    }

    private void OnButtonClick(object sender, ButtonPressedEventArgs e)
    {
        if (e.Button == _toggle)
        {
            PasswordVisible = !PasswordVisible;
        }
    }

    private void ApplyMask()
    {
        Properties.PasswordChar = _passwordVisible ? '\0' : MaskCharacter;
        if (_toggle is not null)
        {
            _toggle.ImageOptions.SvgImage = (_passwordVisible ? HideGlyph : ShowGlyph).Value;
            _toggle.ToolTip = _passwordVisible ? "Hide password" : "Show password";
        }
    }

    private static SvgImage CreateGlyph(string shapes)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(
            $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 16 16'><style type='text/css'>.Black{{fill:#1E1E1E;}}</style>{shapes}</svg>"));
        return SvgImage.FromStream(stream);
    }
}
