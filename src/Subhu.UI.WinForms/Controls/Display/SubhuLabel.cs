using System.ComponentModel;
using System.Text;
using DevExpress.Utils;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;

namespace Subhu.UI.WinForms.Controls;

/// <summary>
/// A label. Put it directly before its editor in the tab order: the access key then moves to the editor, and screen readers
/// use the label as the name of the editor.
/// </summary>
[ToolboxItem(true)]
[Description("A label for an editor or a text.")]
public class SubhuLabel : LabelControl
{
    private static readonly Lazy<SvgImage> RequiredMark = new(CreateRequiredMark);
    private bool _isRequired;

    /// <summary>
    /// Whether a red star follows the text. It only shows that a value is needed: your code validates it. The star uses the
    /// label's <c>ImageOptions</c>, so a label cannot have both a star and an image.
    /// </summary>
    [Category("Subhu UI")]
    [DefaultValue(false)]
    [Description("Shows a red star after the text. It does not validate anything.")]
    public bool IsRequired
    {
        get => _isRequired;
        set
        {
            if (_isRequired == value)
            {
                return;
            }

            _isRequired = value;
            ApplyMark();
        }
    }

    /// <inheritdoc/>
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyMark();
    }

    private void ApplyMark()
    {
        // The designer would save the image into the form's resources.
        if (DesignMode)
        {
            return;
        }

        if (_isRequired)
        {
            ImageOptions.SvgImage = RequiredMark.Value;
            ImageOptions.SvgImageSize = new Size(8, 8);
            ImageAlignToText = ImageAlignToText.RightTop;
        }
        else if (RequiredMark.IsValueCreated && ReferenceEquals(ImageOptions.SvgImage, RequiredMark.Value))
        {
            ImageOptions.SvgImage = null;
            ImageAlignToText = ImageAlignToText.None;
        }
    }

    private static SvgImage CreateRequiredMark()
    {
        // The class "Red" makes DevExpress use the red of the active skin.
        const string Svg =
            "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 16 16'><style type='text/css'>.Red{fill:#D11C1C;}</style>" +
            "<path class='Red' d='M7 1h2v5l4.6-2.1.8 1.8L9.8 7.6l3.4 4.2-1.6 1.2L8 8.9 4.4 13l-1.6-1.2 3.4-4.2L1.6 5.7l.8-1.8L7 6Z'/></svg>";
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(Svg));
        return SvgImage.FromStream(stream);
    }
}
