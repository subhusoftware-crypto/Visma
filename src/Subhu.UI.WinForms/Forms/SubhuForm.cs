using System.ComponentModel;
using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>A form with the colors of the palette, also in its title bar, that can check all its editors at once.</summary>
public class SubhuForm : Form
{
    /// <summary>Creates the form.</summary>
    public SubhuForm()
    {
        DoubleBuffered = true;
        ThemeSubscription.Attach(this, ApplyTheme);
    }

    /// <summary>
    /// Raised at the start of <see cref="ValidateInput"/>. Check the rules of the application here: set the <c>ErrorText</c> of the
    /// editors that are wrong, and clear it on the others.
    /// </summary>
    [Category("Validation")]
    [Description("Raised before the editors are checked. Set or clear ErrorText here.")]
    public event EventHandler? ValidatingInput;

    /// <summary>The background follows the palette, so this property cannot be changed.</summary>
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public override Color BackColor
    {
        get => ThemeColors.Background;
        set
        {
        }
    }

    /// <summary>The text color follows the palette, so this property cannot be changed.</summary>
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public override Color ForeColor
    {
        get => ThemeColors.Text;
        set
        {
        }
    }

    /// <summary>Checks all editors and moves to the first error. Call it before you save.</summary>
    /// <returns><see langword="true"/> when no editor has an error.</returns>
    public bool ValidateInput()
    {
        OnValidatingInput(EventArgs.Empty);
        return SubhuValidation.Validate(this);
    }

    /// <summary>Raises <see cref="ValidatingInput"/>.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnValidatingInput(EventArgs e) => ValidatingInput?.Invoke(this, e);

    /// <inheritdoc/>
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyTitleBar();
    }

    private void ApplyTheme()
    {
        // Standard controls take their colors from the form, and must hear about a change.
        OnBackColorChanged(EventArgs.Empty);
        OnForeColorChanged(EventArgs.Empty);
        ApplyTitleBar();
        Invalidate();
    }

    private void ApplyTitleBar()
    {
        if (IsHandleCreated && TopLevel)
        {
            NativeMethods.SetDarkTitleBar(this, SubhuTheme.Palette.IsDark && !SystemInformation.HighContrast);
        }
    }
}
