using System.Diagnostics.CodeAnalysis;

namespace Subhu.UI.WinForms.Infrastructure;

/// <summary>
/// A native text box that paints its own hint. Windows Forms hides the hint as soon as the text box has the focus, so a form that
/// starts in an empty text box would never show it. It also paints it in a gray that is hard to read on a dark background.
/// </summary>
internal sealed class HintTextBox : TextBox
{
    private const int WmPaint = 0x000F;
    private const int WmStartComposition = 0x010D;
    private const int WmEndComposition = 0x010E;

    // An input method shows its first characters here while the text is still empty.
    private bool _isComposing;
    private bool _wasEmpty = true;
    private bool _hidesHint;

    /// <summary>The hint. It is empty while Windows Forms paints, so that it does not paint the hint too.</summary>
    [AllowNull]
    public override string PlaceholderText
    {
        get => _hidesHint ? string.Empty : base.PlaceholderText;
        set => base.PlaceholderText = value;
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        if (_wasEmpty != (TextLength == 0))
        {
            _wasEmpty = !_wasEmpty;
            RefreshHint();
        }
    }

    protected override void WndProc(ref Message m)
    {
        _hidesHint = m.Msg == WmPaint;
        try
        {
            base.WndProc(ref m);
        }
        finally
        {
            _hidesHint = false;
        }

        switch (m.Msg)
        {
            case WmPaint when !_isComposing && TextLength == 0 && PlaceholderText.Length > 0:
                PaintHint();
                break;
            case WmStartComposition:
            case WmEndComposition:
                _isComposing = m.Msg == WmStartComposition;
                RefreshHint();
                break;
        }
    }

    private void RefreshHint()
    {
        if (PlaceholderText.Length > 0)
        {
            Invalidate();
        }
    }

    // The same place as in Windows Forms.
    private void PaintHint()
    {
        var isRightToLeft = RightToLeft == RightToLeft.Yes;
        var flags = TextFormatFlags.NoPadding | TextFormatFlags.Top | TextFormatFlags.EndEllipsis;
        flags |= isRightToLeft ? TextFormatFlags.RightToLeft : TextFormatFlags.Default;
        var area = ClientRectangle;
        if (TextAlign == HorizontalAlignment.Center)
        {
            flags |= TextFormatFlags.HorizontalCenter;
            area.Offset(0, 1);
        }
        else if (TextAlign == HorizontalAlignment.Right != isRightToLeft)
        {
            flags |= TextFormatFlags.Right;
            area.Offset(0, 1);
        }
        else
        {
            area.Offset(1, 1);
        }

        NativeMethods.HideCaret(Handle);
        using (var graphics = CreateGraphics())
        {
            TextRenderer.DrawText(graphics, PlaceholderText, Font, area, Enabled ? ThemeColors.TextMuted : ThemeColors.DisabledText, BackColor, flags);
        }

        NativeMethods.ShowCaret(Handle);
    }
}
