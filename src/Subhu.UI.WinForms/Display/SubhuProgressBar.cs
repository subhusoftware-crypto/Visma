using System.ComponentModel;
using System.Globalization;
using Subhu.UI.WinForms.Infrastructure;
using Timer = System.Windows.Forms.Timer;

namespace Subhu.UI.WinForms;

/// <summary>Shows the progress of a task, or that work is going on when the amount is unknown.</summary>
[ToolboxItem(true)]
[DefaultProperty(nameof(Value))]
[Description("Shows the progress of a task.")]
public class SubhuProgressBar : Control
{
    private readonly Timer _timer = new() { Interval = 30 };
    private double _value;
    private double _maximum = 100;
    private bool _isIndeterminate;
    private float _phase;

    /// <summary>Creates the progress bar.</summary>
    public SubhuProgressBar()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw,
            true);
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
        _timer.Tick += (_, _) =>
        {
            _phase = (_phase + 0.015f) % 1f;
            Invalidate();
        };
        ThemeSubscription.Attach(this, Invalidate);
    }

    /// <summary>The completed amount, from 0 to <see cref="Maximum"/>.</summary>
    [DefaultValue(0d)]
    [Bindable(true)]
    [Category("Behavior")]
    [Description("The completed amount, from 0 to the maximum.")]
    public double Value
    {
        get => _value;
        set
        {
            if (_value.Equals(value))
            {
                return;
            }

            _value = value;
            Invalidate();
            if (IsHandleCreated)
            {
                AccessibilityNotifyClients(AccessibleEvents.ValueChange, -1);
            }
        }
    }

    /// <summary>The amount that means complete.</summary>
    [DefaultValue(100d)]
    [Category("Behavior")]
    [Description("The amount that means complete.")]
    public double Maximum
    {
        get => _maximum;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
            _maximum = value;
            Invalidate();
        }
    }

    /// <summary>Whether the amount of work is unknown.</summary>
    [DefaultValue(false)]
    [Category("Behavior")]
    [Description("Whether the amount of work is unknown.")]
    public bool IsIndeterminate
    {
        get => _isIndeterminate;
        set
        {
            _isIndeterminate = value;
            UpdateTimer();
            Invalidate();
        }
    }

    private double Fraction => Math.Clamp(_value / _maximum, 0, 1);

    /// <inheritdoc/>
    protected override Size DefaultSize => new(200, 8);

    /// <inheritdoc/>
    protected override AccessibleObject CreateAccessibilityInstance() => new ProgressAccessibleObject(this);

    /// <inheritdoc/>
    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        UpdateTimer();
    }

    /// <inheritdoc/>
    protected override void OnPaint(PaintEventArgs e)
    {
        var graphics = e.Graphics;
        graphics.Clear(Painter.Backdrop(this));
        Painter.Box(graphics, ClientRectangle, Height / 2, ThemeColors.Border, ThemeColors.Border, 1);

        var bar = ClientRectangle;
        if (_isIndeterminate)
        {
            bar.Width = Width / 3;
            bar.X = SystemInformation.UIEffectsEnabled ? (int)(_phase * (Width + bar.Width)) - bar.Width : bar.Width;
        }
        else
        {
            bar.Width = (int)Math.Round(Width * Fraction);
            bar.X = RightToLeft == RightToLeft.Yes ? Width - bar.Width : 0;
        }

        if (bar.Width > 0)
        {
            Painter.Box(graphics, bar, Height / 2, ThemeColors.Accent, ThemeColors.Accent, 1);
        }

        base.OnPaint(e);
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Dispose();
        }

        base.Dispose(disposing);
    }

    // Users who turn off animation in Windows get a still bar.
    private void UpdateTimer() => _timer.Enabled = _isIndeterminate && Visible && !DesignMode && SystemInformation.UIEffectsEnabled;

    private sealed class ProgressAccessibleObject(SubhuProgressBar owner) : ControlAccessibleObject(owner)
    {
        public override AccessibleRole Role => AccessibleRole.ProgressBar;

        public override string? Value => owner.IsIndeterminate
            ? SubhuText.Get(SubhuTextKey.Busy)
            : owner.Fraction.ToString("P0", CultureInfo.CurrentCulture);
    }
}
