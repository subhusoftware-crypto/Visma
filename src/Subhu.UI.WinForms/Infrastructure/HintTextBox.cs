namespace Subhu.UI.WinForms.Infrastructure;

/// <summary>
/// A native text box that keeps its hint until something is typed. Windows Forms hides the hint as soon as the text box has the
/// focus, so a form that starts in an empty text box would never show it.
/// </summary>
internal sealed class HintTextBox : TextBox
{
    private const int WmPaint = 0x000F;
    private const int WmStartComposition = 0x010D;
    private const int WmEndComposition = 0x010E;

    // An input method shows its first characters here while the text is still empty.
    private bool _isComposing;
    private bool _wasEmpty = true;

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
        base.WndProc(ref m);
        switch (m.Msg)
        {
            case WmPaint when Focused && !_isComposing && TextLength == 0 && PlaceholderText.Length > 0:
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
        if (Focused && PlaceholderText.Length > 0)
        {
            Invalidate();
        }
    }

    // The same place and color as Windows Forms uses without the focus, so that the hint does not move.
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
            TextRenderer.DrawText(graphics, PlaceholderText, Font, area, SystemColors.GrayText, BackColor, flags);
        }

        NativeMethods.ShowCaret(Handle);
    }
}
