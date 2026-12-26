using Subhu.UI.WinForms.Infrastructure;
using Timer = System.Windows.Forms.Timer;

namespace Subhu.UI.WinForms;

/// <summary>
/// Shows short messages that do not take focus or stop work. Do not use a toast for something the user must act
/// on: use <see cref="SubhuDialog"/>.
/// </summary>
public static class SubhuToast
{
    private static readonly TimeSpan DefaultDuration = TimeSpan.FromSeconds(6);
    private static readonly List<ToastForm> Open = [];

    /// <summary>
    /// Shows a toast in the lower corner of the owner's screen. Call it on the UI thread.
    /// </summary>
    /// <param name="owner">A control on the screen where the toast appears.</param>
    /// <param name="message">The message.</param>
    /// <param name="severity">The meaning of the message.</param>
    /// <param name="duration">
    /// How long the toast stays. By default errors stay until the user closes them and other messages stay for six
    /// seconds. Use <see cref="Timeout.InfiniteTimeSpan"/> to keep any toast open. The time restarts while the
    /// pointer is over the toast.
    /// </param>
    public static void Show(Control owner, string message, SubhuSeverity severity = SubhuSeverity.Info, TimeSpan? duration = null)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        var stay = duration ?? (severity == SubhuSeverity.Error ? Timeout.InfiniteTimeSpan : DefaultDuration);
        var toast = new ToastForm(owner, message, severity, stay);
        toast.FormClosed += (_, _) =>
        {
            Open.Remove(toast);
            Arrange();
        };
        Open.Add(toast);
        toast.Show();
        Arrange();

        // The toast never has focus, so the message is announced through the window the user works in.
        (owner.FindForm() ?? owner).Announce($"{SubhuText.ForSeverity(severity)}: {message}");
    }

    /// <summary>Closes all open toasts.</summary>
    public static void CloseAll()
    {
        foreach (var toast in Open.ToArray())
        {
            toast.Close();
        }
    }

    private static void Arrange()
    {
        foreach (var group in Open.GroupBy(toast => toast.TargetScreen.DeviceName))
        {
            var area = group.First().TargetScreen.WorkingArea;
            var bottom = area.Bottom;
            foreach (var toast in group.Reverse())
            {
                var gap = toast.LogicalToDeviceUnits(12);
                bottom -= toast.Height + gap;
                toast.Location = new Point(area.Right - toast.Width - gap, bottom);
            }
        }
    }

    private sealed class ToastForm : Form
    {
        private const int WsExTopmost = 0x00000008;
        private const int WsExToolWindow = 0x00000080;
        private const int WsExNoActivate = 0x08000000;

        private readonly string _message;
        private readonly SubhuSeverity _severity;
        private readonly Timer? _timer;

        public ToastForm(Control owner, string message, SubhuSeverity severity, TimeSpan duration)
        {
            _message = message;
            _severity = severity;
            TargetScreen = Screen.FromControl(owner);

            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Font = owner.Font;
            RightToLeft = owner.RightToLeft;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Location = TargetScreen.WorkingArea.Location;
            ShowInTaskbar = false;
            AutoScaleMode = AutoScaleMode.None;
            AccessibleRole = AccessibleRole.Alert;
            AccessibleName = message;
            Cursor = Cursors.Hand;

            if (duration > TimeSpan.Zero)
            {
                _timer = new Timer { Interval = (int)Math.Min(duration.TotalMilliseconds, int.MaxValue) };
                _timer.Tick += (_, _) => Close();
                _timer.Start();
            }
        }

        public Screen TargetScreen { get; }

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                var parameters = base.CreateParams;
                parameters.ExStyle |= WsExTopmost | WsExToolWindow | WsExNoActivate;
                return parameters;
            }
        }

        private Size TextLimit => new(LogicalToDeviceUnits(280), int.MaxValue);

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            var text = TextRenderer.MeasureText(_message, Font, TextLimit, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            Size = new Size(LogicalToDeviceUnits(360), Math.Max(LogicalToDeviceUnits(48), text.Height + LogicalToDeviceUnits(26)));
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _timer?.Stop();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _timer?.Start();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            Close();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var graphics = e.Graphics;
            var color = ThemeColors.ForSeverity(_severity);
            graphics.Clear(ThemeColors.Surface);
            using (var border = new Pen(ThemeColors.BorderStrong))
            {
                graphics.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
            }

            using (var bar = new SolidBrush(color))
            {
                graphics.FillRectangle(bar, 0, 0, LogicalToDeviceUnits(4), Height);
            }

            var glyph = LogicalToDeviceUnits(18);
            Painter.SeverityGlyph(
                graphics,
                new Rectangle(LogicalToDeviceUnits(16), LogicalToDeviceUnits(14), glyph, glyph),
                _severity,
                color,
                ThemeColors.OnAccent,
                this.Scale() * 1.2f);

            var text = new Rectangle(LogicalToDeviceUnits(44), 0, TextLimit.Width, Height);
            var height = TextRenderer.MeasureText(_message, Font, TextLimit, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
            text.Y = (Height - height) / 2;
            text.Height = height;
            TextRenderer.DrawText(
                graphics, _message, Font, text, ThemeColors.Text, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);

            var close = LogicalToDeviceUnits(28);
            Painter.Cross(graphics, new Rectangle(Width - close, 0, close, close), ThemeColors.TextMuted, this.Scale());
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer?.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
