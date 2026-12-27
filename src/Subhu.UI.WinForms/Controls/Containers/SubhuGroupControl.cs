using System.ComponentModel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using Subhu.UI.WinForms.Appearance;

namespace Subhu.UI.WinForms.Controls;

/// <summary>A group box. With <see cref="SubhuTheme.Standard"/>, the caption is dark blue.</summary>
/// <remarks>The skin paints captions with an image, HTML text or buttons, and captions that are not at the top.</remarks>
[ToolboxItem(true)]
[Description("A group box with a caption.")]
public class SubhuGroupControl : GroupControl
{
    private const int CaptionPadding = 8;

    /// <inheritdoc/>
    protected override void RaiseCustomDrawCaption(GroupCaptionCustomDrawEventArgs e)
    {
        base.RaiseCustomDrawCaption(e);
        if (e.Handled || AppearancePolicy.GroupCaption is not { } colors || !HasPlainTopCaption)
        {
            return;
        }

        // The skin ignores the background color of the caption, so the bar is painted here.
        e.Cache.FillRectangle(colors.Back, e.CaptionBounds);
        using var format = new StringFormat
        {
            Alignment = StringAlignment.Near,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap,
        };
        if (RightToLeft == RightToLeft.Yes)
        {
            format.FormatFlags |= StringFormatFlags.DirectionRightToLeft;
        }

        var bounds = Rectangle.Inflate(e.CaptionBounds, -LogicalToDeviceUnits(CaptionPadding), 0);
        e.Cache.DrawString(e.Info.Caption, e.Info.AppearanceCaption.Font, e.Cache.GetSolidBrush(colors.Fore), bounds, format);
        e.Handled = true;
    }

    private bool HasPlainTopCaption =>
        ShowCaption && CaptionLocation is Locations.Default or Locations.Top && !AllowHtmlText && CustomHeaderButtons.Count == 0
        && CaptionImageOptions.Image is null && CaptionImageOptions.SvgImage is null;
}
