using System.ComponentModel;
using System.Globalization;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Subhu.UI.WinForms.Behaviors;

namespace Subhu.UI.WinForms.Controls;

/// <summary>
/// A number editor with up and down buttons. The format changes what the user sees and can type. A value set by code is never
/// rounded.
/// </summary>
[ToolboxItem(true)]
[Description("A number editor with up and down buttons.")]
public class SubhuSpinEdit : SpinEdit
{
    private bool _blankWhenZero;
    private bool _hasFormat;

    /// <summary>Creates the editor.</summary>
    public SubhuSpinEdit()
    {
        EditorDefaults.Attach(this);
        CustomDisplayText += OnCustomDisplayText;
    }

    /// <summary>
    /// The number of decimals shown and accepted. It sets <c>Properties.IsFloatValue</c> and the mask.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is negative or larger than 28.</exception>
    [Category("Subhu UI")]
    [Description("The number of decimals shown and accepted.")]
    public int DecimalPlaces
    {
        get
        {
            if (!Properties.IsFloatValue)
            {
                return 0;
            }

            var mask = Properties.EditMask ?? string.Empty;
            return mask.Length > 1 && int.TryParse(mask.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out var places)
                ? places
                : CultureInfo.CurrentCulture.NumberFormat.NumberDecimalDigits;
        }
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, SubhuNumberRules.MaxDecimalPlaces);
            ApplyFormat(value, ThousandsSeparator);
        }
    }

    /// <summary>Whether the number has group separators. It sets the mask.</summary>
    [Category("Subhu UI")]
    [Description("Whether the number has group separators.")]
    public bool ThousandsSeparator
    {
        get => Properties.EditMask is { Length: > 0 } mask && mask[0] is 'n' or 'N';
        set => ApplyFormat(DecimalPlaces, value);
    }

    /// <summary>Whether a zero is shown as empty while the editor does not have the focus. The value stays zero.</summary>
    [Category("Subhu UI")]
    [DefaultValue(false)]
    [Description("Shows a zero as empty while the editor does not have the focus. The value stays zero.")]
    public bool BlankWhenZero
    {
        get => _blankWhenZero;
        set
        {
            if (_blankWhenZero != value)
            {
                _blankWhenZero = value;
                LayoutChanged();
            }
        }
    }

    // The designer calls these by name. A mask that was set later in another way, such as "c2", must win.
    private bool ShouldSerializeDecimalPlaces() => _hasFormat && Properties.EditMask is { Length: > 0 } mask && mask[0] is 'n' or 'f';

    private bool ShouldSerializeThousandsSeparator() => ShouldSerializeDecimalPlaces();

    private void ApplyFormat(int decimalPlaces, bool thousandsSeparator)
    {
        _hasFormat = true;
        Properties.IsFloatValue = decimalPlaces > 0;
        Properties.EditMask = string.Create(CultureInfo.InvariantCulture, $"{(thousandsSeparator ? 'n' : 'f')}{decimalPlaces}");
        Properties.UseMaskAsDisplayFormat = true;
    }

    private void OnCustomDisplayText(object? sender, CustomDisplayTextEventArgs e)
    {
        if (BlankWhenZero && e.Value is decimal or int or long or double && Convert.ToDecimal(e.Value, CultureInfo.CurrentCulture) == 0)
        {
            e.DisplayText = string.Empty;
        }
    }
}
