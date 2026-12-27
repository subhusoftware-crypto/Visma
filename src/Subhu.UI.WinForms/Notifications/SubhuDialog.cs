using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>The buttons of a <see cref="SubhuDialog"/>.</summary>
public enum SubhuDialogButtons
{
    /// <summary>One button that closes the dialog.</summary>
    Ok,

    /// <summary>A button to continue and a button to go back.</summary>
    OkCancel,

    /// <summary>Two answers. The user must choose one.</summary>
    YesNo,

    /// <summary>Two answers and a button to go back.</summary>
    YesNoCancel,
}

/// <summary>Shows messages and questions that the user must answer before work continues.</summary>
public static class SubhuDialog
{
    /// <summary>Shows a dialog and waits for the answer. Call it on the UI thread.</summary>
    /// <param name="owner">The window that the dialog belongs to.</param>
    /// <param name="message">The message or question.</param>
    /// <param name="title">The dialog title.</param>
    /// <param name="severity">The meaning of the message.</param>
    /// <param name="buttons">The available answers.</param>
    /// <param name="defaultResult">
    /// The answer that has focus when the dialog opens. Choose the safe answer for actions that cannot be undone.
    /// </param>
    /// <returns>The answer. Escape gives <see cref="DialogResult.Cancel"/>, or OK when that is the only button.</returns>
    public static DialogResult Show(
        IWin32Window? owner,
        string message,
        string title,
        SubhuSeverity severity = SubhuSeverity.Info,
        SubhuDialogButtons buttons = SubhuDialogButtons.Ok,
        DialogResult defaultResult = DialogResult.None)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(title);

        using var form = new DialogForm(owner as Control, message, title, severity, buttons, defaultResult);
        return form.ShowDialog(owner);
    }

    private sealed class DialogForm : Form
    {
        private readonly SubhuButton? _defaultButton;

        public DialogForm(
            Control? owner, string message, string title, SubhuSeverity severity, SubhuDialogButtons buttons, DialogResult defaultResult)
        {
            var results = GetResults(buttons);
            var canCancel = results.Contains(DialogResult.Cancel) || results.Length == 1;

            SuspendLayout();
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            if (owner is not null)
            {
                Font = owner.Font;
                RightToLeft = owner.RightToLeft;
                RightToLeftLayout = owner.RightToLeft == RightToLeft.Yes;
            }

            Text = title;
            AccessibleDescription = message;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = owner is null ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            ControlBox = canCancel;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            BackColor = ThemeColors.Surface;
            ForeColor = ThemeColors.Text;

            var glyph = new SeverityIcon(severity) { Size = new Size(28, 28), Margin = new Padding(20, 20, 0, 12) };
            var text = new Label
            {
                Text = message,
                AutoSize = true,
                UseMnemonic = false,
                MinimumSize = new Size(220, 28),
                MaximumSize = new Size(420, 0),
                Margin = new Padding(14, 22, 24, 16),
            };
            var bar = new FlowLayoutPanel
            {
                AutoSize = true,
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                BackColor = ThemeColors.Background,
                Padding = new Padding(12, 10, 12, 10),
                Margin = Padding.Empty,
                WrapContents = false,
            };

            var focused = defaultResult != DialogResult.None && results.Contains(defaultResult) ? defaultResult : results[0];
            for (var index = results.Length - 1; index >= 0; index--)
            {
                var result = results[index];
                var button = new SubhuButton
                {
                    Text = SubhuText.Get(GetTextKey(result)),
                    DialogResult = result,
                    Kind = index > 0 ? SubhuButtonKind.Secondary
                        : severity == SubhuSeverity.Error && results.Length > 1 ? SubhuButtonKind.Danger : SubhuButtonKind.Primary,
                    TabIndex = index,
                    MinimumSize = new Size(88, 32),
                    Margin = new Padding(4, 0, 4, 0),
                    AutoSize = true,
                };
                bar.Controls.Add(button);
                if (result == focused)
                {
                    _defaultButton = button;
                    AcceptButton = button;
                }

                if (result == DialogResult.Cancel || results.Length == 1)
                {
                    CancelButton = button;
                }
            }

            var layout = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2, RowCount = 2 };
            layout.Controls.Add(glyph, 0, 0);
            layout.Controls.Add(text, 1, 0);
            layout.Controls.Add(bar, 0, 1);
            layout.SetColumnSpan(bar, 2);
            Controls.Add(layout);
            ResumeLayout(performLayout: true);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _defaultButton?.Focus();
        }

        private static DialogResult[] GetResults(SubhuDialogButtons buttons) => buttons switch
        {
            SubhuDialogButtons.OkCancel => [DialogResult.OK, DialogResult.Cancel],
            SubhuDialogButtons.YesNo => [DialogResult.Yes, DialogResult.No],
            SubhuDialogButtons.YesNoCancel => [DialogResult.Yes, DialogResult.No, DialogResult.Cancel],
            _ => [DialogResult.OK],
        };

        private static SubhuTextKey GetTextKey(DialogResult result) => result switch
        {
            DialogResult.Cancel => SubhuTextKey.Cancel,
            DialogResult.Yes => SubhuTextKey.Yes,
            DialogResult.No => SubhuTextKey.No,
            _ => SubhuTextKey.Ok,
        };
    }
}
