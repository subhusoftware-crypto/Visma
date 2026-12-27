using System.ComponentModel;
using System.Globalization;
using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>
/// A date editor with typed input and a calendar. The value can be empty. Up and Down change the day; F4 or
/// Alt+Down opens the calendar.
/// </summary>
[ToolboxItem(true)]
[Description("A date editor with typed input and a calendar.")]
public class SubhuDatePicker : SubhuValueBox<DateTime>
{
    // The range that the native calendar can show.
    private static readonly DateTime Earliest = new(1753, 1, 1);
    private static readonly DateTime Latest = new(9998, 12, 31);

    private ToolStripDropDown? _popup;
    private MonthCalendar? _calendar;
    private DateTime _minimum = Earliest;
    private DateTime _maximum = Latest;
    private string _format = "d";

    /// <summary>The earliest accepted date.</summary>
    [Category("Data")]
    [Description("The earliest accepted date.")]
    public DateTime Minimum
    {
        get => _minimum;
        set => _minimum = value.Date < Earliest ? Earliest : value.Date;
    }

    /// <summary>The latest accepted date.</summary>
    [Category("Data")]
    [Description("The latest accepted date.")]
    public DateTime Maximum
    {
        get => _maximum;
        set => _maximum = value.Date > Latest ? Latest : value.Date;
    }

    /// <summary>The date format. The default is the short date of the current culture.</summary>
    [DefaultValue("d")]
    [Localizable(true)]
    [Category("Appearance")]
    [Description("The .NET date format. The default is the short date of the current culture.")]
    public string Format
    {
        get => _format;
        set
        {
            Commit();
            _format = string.IsNullOrWhiteSpace(value) ? "d" : value;
            if (HasValidInput)
            {
                ShowValue();
            }
        }
    }

    private protected override int ButtonCount => 1;

    /// <summary>Opens the calendar.</summary>
    public void OpenCalendar()
    {
        if (ReadOnly || !Enabled)
        {
            return;
        }

        var (popup, calendar) = GetPopup();
        calendar.MinDate = Minimum;
        calendar.MaxDate = Maximum;
        calendar.SetDate(Clamp(Value ?? DateTime.Today));
        popup.RightToLeft = RightToLeft;
        popup.Show(this, new Point(0, Height));
        calendar.Focus();
    }

    private protected override bool TryRead(string text, out DateTime? value, out string? error)
    {
        value = null;
        error = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        if (!DateTime.TryParseExact(text, Format, Culture, DateTimeStyles.AllowWhiteSpaces, out var date) &&
            !DateTime.TryParse(text, Culture, DateTimeStyles.AllowWhiteSpaces, out date))
        {
            error = SubhuText.Get(SubhuTextKey.InvalidDate);
            return false;
        }

        date = date.Date;
        if (date < Minimum || date > Maximum)
        {
            error = SubhuText.Format(SubhuTextKey.OutOfRange, Write(Minimum), Write(Maximum));
            return false;
        }

        value = date;
        return true;
    }

    private protected override string Write(DateTime value) => value.ToString(Format, Culture);

    private protected override DateTime Coerce(DateTime value) => value.Date;

    private protected override DateTime? Step(DateTime? value, bool up)
    {
        var date = Clamp(value ?? DateTime.Today);
        if (value is null)
        {
            return date;
        }

        return up
            ? date < Maximum ? date.AddDays(1) : date
            : date > Minimum ? date.AddDays(-1) : date;
    }

    private protected override void PaintButton(Graphics graphics, int index, Rectangle area, Color color) =>
        Painter.Calendar(graphics, area, color, this.Scale());

    private protected override void OnButtonClick(int index) => OpenCalendar();

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyData is Keys.F4 or (Keys.Alt | Keys.Down))
        {
            OpenCalendar();
            e.Handled = true;
            e.SuppressKeyPress = true;
            return;
        }

        base.OnKeyDown(e);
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

    private DateTime Clamp(DateTime date) => date < Minimum ? Minimum : date > Maximum ? Maximum : date;

    private (ToolStripDropDown Popup, MonthCalendar Calendar) GetPopup()
    {
        if (_popup is not null && _calendar is not null)
        {
            return (_popup, _calendar);
        }

        _calendar = new MonthCalendar
        {
            MaxSelectionCount = 1,
            AccessibleName = SubhuText.Get(SubhuTextKey.ShowCalendar),
        };
        _calendar.DateSelected += (_, e) => Accept(e.Start);
        _calendar.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                Accept(_calendar.SelectionStart);
                e.Handled = true;
            }
        };

        _popup = new ToolStripDropDown { Padding = Padding.Empty };
        _popup.Items.Add(new ToolStripControlHost(_calendar) { Margin = Padding.Empty, Padding = Padding.Empty });
        _popup.Closed += (_, _) => Inner.Focus();
        return (_popup, _calendar);
    }

    private void Accept(DateTime date)
    {
        Value = date;
        _popup?.Close();
        SelectAll();
    }

    private bool ShouldSerializeMinimum() => _minimum != Earliest;

    private void ResetMinimum() => _minimum = Earliest;

    private bool ShouldSerializeMaximum() => _maximum != Latest;

    private void ResetMaximum() => _maximum = Latest;
}
