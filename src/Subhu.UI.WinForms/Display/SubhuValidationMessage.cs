using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>
/// Shows a message with a severity symbol. Set <see cref="Editor"/> to show the active error of an editor, or set
/// <see cref="Control.Text"/> directly. The control is blank while it has no text.
/// </summary>
[ToolboxItem(true)]
[Description("Shows the active error of an editor, or any message with a severity.")]
public class SubhuValidationMessage : Control
{
    private ISubhuEditor? _editor;
    private SubhuSeverity _severity = SubhuSeverity.Error;

    /// <summary>Creates the control.</summary>
    public SubhuValidationMessage()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw,
            true);
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
        AccessibleRole = AccessibleRole.StaticText;
        ThemeSubscription.Attach(this, Invalidate);
    }

    /// <summary>The editor whose active error is shown.</summary>
    [DefaultValue(null)]
    [Category("Behavior")]
    [Description("The editor whose active error is shown.")]
    [TypeConverter(typeof(ReferenceConverter))]
    public ISubhuEditor? Editor
    {
        get => _editor;
        set
        {
            if (_editor is not null)
            {
                _editor.ActiveErrorChanged -= OnEditorErrorChanged;
            }

            _editor = value;
            if (value is not null)
            {
                value.ActiveErrorChanged += OnEditorErrorChanged;
                Text = value.ActiveError;
            }
        }
    }

    /// <summary>The severity of the message.</summary>
    [DefaultValue(SubhuSeverity.Error)]
    [Category("Appearance")]
    [Description("The severity of the message.")]
    public SubhuSeverity Severity
    {
        get => _severity;
        set
        {
            _severity = value;
            Invalidate();
        }
    }

    /// <summary>The message.</summary>
    [AllowNull]
    public override string Text
    {
        get => base.Text;
        set => base.Text = value;
    }

    // The text of a linked editor is not a setting of this control: saved, it would replace a translated error.
    private bool ShouldSerializeText() => _editor is null && Text.Length > 0;

    /// <inheritdoc/>
    protected override Size DefaultSize => new(200, 20);

    /// <inheritdoc/>
    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        Invalidate();
    }

    /// <inheritdoc/>
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Painter.Backdrop(this));
        if (Text.Length > 0)
        {
            var size = LogicalToDeviceUnits(14);
            var rightToLeft = RightToLeft == RightToLeft.Yes;
            var glyph = new Rectangle(rightToLeft ? Width - size - 1 : 0, Math.Min(LogicalToDeviceUnits(3), (Height - size) / 2), size, size);
            var color = ThemeColors.ForSeverity(_severity);
            Painter.SeverityGlyph(e.Graphics, glyph, _severity, color, ThemeColors.OnAccent, this.Scale());

            var gap = LogicalToDeviceUnits(4);
            var area = rightToLeft
                ? Rectangle.FromLTRB(0, 0, glyph.Left - gap, Height)
                : Rectangle.FromLTRB(glyph.Right + gap, 0, Width, Height);
            var flags = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
            flags |= rightToLeft ? TextFormatFlags.Right | TextFormatFlags.RightToLeft : TextFormatFlags.Left;
            TextRenderer.DrawText(
                e.Graphics, Text, Font, area, SystemInformation.HighContrast ? ThemeColors.Text : color, flags);
        }

        base.OnPaint(e);
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Editor = null;
        }

        base.Dispose(disposing);
    }

    private void OnEditorErrorChanged(object? sender, EventArgs e) => Text = _editor?.ActiveError;
}
