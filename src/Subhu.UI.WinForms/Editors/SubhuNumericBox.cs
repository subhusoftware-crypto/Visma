using System.ComponentModel;
using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>A number editor with a range and up and down buttons. The value can be empty.</summary>
[ToolboxItem(true)]
[Description("A number editor with a range and up and down buttons.")]
public class SubhuNumericBox : SubhuValueBox<decimal>
{
    private SubhuNumberRules _rules = new();

    /// <summary>Creates the editor.</summary>
    public SubhuNumericBox() => Inner.TextAlign = HorizontalAlignment.Right;

    /// <summary>The smallest accepted value.</summary>
    [Category("Data")]
    [Description("The smallest accepted value.")]
    public decimal Minimum
    {
        get => _rules.Minimum;
        set => ChangeRules(_rules with { Minimum = value });
    }

    /// <summary>The largest accepted value.</summary>
    [Category("Data")]
    [Description("The largest accepted value.")]
    public decimal Maximum
    {
        get => _rules.Maximum;
        set => ChangeRules(_rules with { Maximum = value });
    }

    /// <summary>The amount added or removed by the buttons and by the Up and Down keys.</summary>
    [DefaultValue(typeof(decimal), "1")]
    [Category("Data")]
    [Description("The amount added or removed by one step.")]
    public decimal Increment
    {
        get => _rules.Increment;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            _rules = _rules with { Increment = value };
        }
    }

    /// <summary>The number of decimals kept and shown.</summary>
    [DefaultValue(0)]
    [Category("Data")]
    [Description("The number of decimals kept and shown.")]
    public int DecimalPlaces
    {
        get => _rules.DecimalPlaces;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, SubhuNumberRules.MaxDecimalPlaces);
            ChangeRules(_rules with { DecimalPlaces = value });
        }
    }

    /// <summary>Whether the formatted value contains group separators.</summary>
    [DefaultValue(false)]
    [Category("Appearance")]
    [Description("Whether the formatted value contains group separators.")]
    public bool ThousandsSeparator
    {
        get => _rules.ThousandsSeparator;
        set => ChangeRules(_rules with { ThousandsSeparator = value });
    }

    /// <summary>Whether a zero is shown as empty until the user enters the editor. The value stays zero.</summary>
    [DefaultValue(false)]
    [Category("Appearance")]
    [Description("Shows a zero as empty until the user enters the editor. The value stays zero.")]
    public bool BlankWhenZero
    {
        get;
        set
        {
            field = value;
            RefreshText();
        }
    }

    private protected override int ButtonCount => 1;

    /// <inheritdoc/>
    protected override void OnEnter(EventArgs e)
    {
        base.OnEnter(e);
        RefreshText();
        SelectAll();
    }

    /// <inheritdoc/>
    protected override void OnLeave(EventArgs e)
    {
        base.OnLeave(e);
        RefreshText();
    }

    private protected override bool TryRead(string text, out decimal? value, out string? error) =>
        _rules.TryParse(text, Culture, out value, out error);

    private protected override string Write(decimal value) =>
        BlankWhenZero && value == 0 && !IsEntered ? string.Empty : _rules.Format(value, Culture);

    /// <summary>
    /// Values from code are kept as they are, even when they are out of range: designer code can set the value
    /// before the range, and changing stored data silently would hide a problem.
    /// </summary>
    private protected override decimal Coerce(decimal value) => value;

    private protected override decimal? Step(decimal? value, bool up) => _rules.Step(value, up);

    private protected override void PaintButton(Graphics graphics, int index, Rectangle area, Color color)
    {
        var half = area.Height / 2;
        Painter.Chevron(graphics, new Rectangle(area.X, area.Y + half / 4, area.Width, half * 3 / 4), color, up: true, this.Scale());
        Painter.Chevron(graphics, new Rectangle(area.X, area.Y + half, area.Width, half * 3 / 4), color, up: false, this.Scale());
    }

    private protected override void OnButtonClick(int index) =>
        StepValue(up: PointToClient(MousePosition).Y < Height / 2);

    private void ChangeRules(SubhuNumberRules rules)
    {
        // Read typed text under the old rules, so that a rule change does not discard it.
        Commit();
        _rules = rules;
        if (HasValidInput)
        {
            ShowValue();
        }
    }

    private bool ShouldSerializeMinimum() => Minimum != decimal.MinValue;

    private void ResetMinimum() => Minimum = decimal.MinValue;

    private bool ShouldSerializeMaximum() => Maximum != decimal.MaxValue;

    private void ResetMaximum() => Maximum = decimal.MaxValue;
}
