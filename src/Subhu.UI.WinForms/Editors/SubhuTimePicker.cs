using System.ComponentModel;
using System.Globalization;
using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>A time editor with typed input and up and down buttons. The value can be empty.</summary>
[ToolboxItem(true)]
[Description("A time editor with typed input and up and down buttons.")]
public class SubhuTimePicker : SubhuValueBox<TimeOnly>
{
    private int _stepMinutes = 15;
    private string _format = "t";

    /// <summary>The minutes added or removed by one step.</summary>
    [DefaultValue(15)]
    [Category("Data")]
    [Description("The minutes added or removed by one step.")]
    public int StepMinutes
    {
        get => _stepMinutes;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
            _stepMinutes = value;
        }
    }

    /// <summary>The time format. The default is the short time of the current culture.</summary>
    [DefaultValue("t")]
    [Localizable(true)]
    [Category("Appearance")]
    [Description("The .NET time format. The default is the short time of the current culture.")]
    public string Format
    {
        get => _format;
        set
        {
            Commit();
            _format = string.IsNullOrWhiteSpace(value) ? "t" : value;
            if (HasValidInput)
            {
                ShowValue();
            }
        }
    }

    private protected override int ButtonCount => 1;

    private protected override bool TryRead(string text, out TimeOnly? value, out string? error)
    {
        value = null;
        error = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        if (!TimeOnly.TryParseExact(text, Format, Culture, DateTimeStyles.AllowWhiteSpaces, out var time) &&
            !TimeOnly.TryParse(text, Culture, DateTimeStyles.AllowWhiteSpaces, out time))
        {
            error = SubhuText.Get(SubhuTextKey.InvalidTime);
            return false;
        }

        value = time;
        return true;
    }

    private protected override string Write(TimeOnly value) => value.ToString(Format, Culture);

    private protected override TimeOnly? Step(TimeOnly? value, bool up) =>
        (value ?? TimeOnly.MinValue).AddMinutes(up ? StepMinutes : -StepMinutes);

    private protected override void PaintButton(Graphics graphics, int index, Rectangle area, Color color)
    {
        var half = area.Height / 2;
        Painter.Chevron(graphics, new Rectangle(area.X, area.Y + half / 4, area.Width, half * 3 / 4), color, up: true, this.Scale());
        Painter.Chevron(graphics, new Rectangle(area.X, area.Y + half, area.Width, half * 3 / 4), color, up: false, this.Scale());
    }

    private protected override void OnButtonClick(int index) =>
        StepValue(up: PointToClient(MousePosition).Y < Height / 2);
}
