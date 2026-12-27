using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Subhu.UI.WinForms.Controls;

namespace Subhu.UI.WinForms.Gallery;

/// <summary>Shows every control as a small master form. It is built in code so that it can be read from top to bottom.</summary>
internal sealed class GalleryForm : XtraForm
{
    private const int RowHeight = 40;
    private int _tabIndex;

    public GalleryForm()
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = "Subhu UI for Windows Forms";
        ClientSize = new Size(900, 560);
        StartPosition = FormStartPosition.CenterScreen;

        var product = new SubhuGroupControl { Text = "Product", Bounds = new Rectangle(12, 12, 430, 480) };
        AddField(product, 0, "&Name", new SubhuTextEdit { EntryShortcuts = true, Properties = { NullValuePrompt = "Product name" } }, isRequired: true);
        AddField(product, 1, "&Unit", CreateUnits());
        AddField(product, 2, "&Rate", new SubhuSpinEdit { DecimalPlaces = 2, ThousandsSeparator = true, Value = 1234.5m });
        AddField(product, 3, "&Stock", new SubhuSpinEdit { DecimalPlaces = 3, BlankWhenZero = true });
        AddField(product, 4, "&Date", new SubhuDateEdit { DateTime = new DateTime(2026, 12, 27) });
        AddField(product, 5, "&Folder", new SubhuButtonEdit { Text = @"C:\Images" });
        AddField(product, 6, "&Code", new SubhuTextEdit { Text = "PRD-0001", ReadOnly = true });
        AddField(product, 7, "Status", new SubhuTextEdit { Text = "Posted", Enabled = false });
        AddField(product, 8, "N&otes", new SubhuMemoEdit { Text = "Enter starts a new line." }, height: 80);

        var user = new SubhuGroupControl { Text = "User", Bounds = new Rectangle(458, 12, 430, 180) };
        AddField(user, 0, "&Login", new SubhuTextEdit { Text = "store" }, isRequired: true);
        AddField(user, 1, "&Password", new SubhuPasswordEdit { Text = "example" }, isRequired: true);
        user.Controls.Add(new SubhuCheckEdit { Text = "&Active", Checked = true, Bounds = new Rectangle(130, 122, 130, 28), TabIndex = _tabIndex++ });
        user.Controls.Add(new SubhuCheckEdit { Text = "Locked", Enabled = false, Bounds = new Rectangle(270, 122, 130, 28), TabIndex = _tabIndex++ });

        var look = new SubhuGroupControl { Text = "Look", Bounds = new Rectangle(458, 208, 430, 140) };
        var theme = CreateChoice(Enum.GetValues<SubhuTheme>(), SubhuUI.Options.Theme);
        theme.SelectedIndexChanged += (_, _) => SubhuUI.Initialize(options => options.Theme = (SubhuTheme)theme.SelectedValue!);
        AddField(look, 0, "&Theme", theme);
        var density = CreateChoice(Enum.GetValues<SubhuDensity>(), SubhuUI.Options.Density);
        density.SelectedIndexChanged += (_, _) => SubhuUI.Initialize(options => options.Density = (SubhuDensity)density.SelectedValue!);
        AddField(look, 1, "D&ensity", density);

        var footer = new SubhuPanel { Dock = DockStyle.Bottom, Height = 52 };
        var x = 12;
        foreach (var kind in Enum.GetValues<SubhuButtonKind>())
        {
            footer.Controls.Add(new SubhuButton { Text = kind.ToString(), Kind = kind, Bounds = new Rectangle(x, 10, 110, 32), TabIndex = _tabIndex++ });
            x += 118;
        }

        footer.Controls.Add(new SubhuButton { Text = "Disabled", Enabled = false, Bounds = new Rectangle(x, 10, 110, 32) });
        Controls.AddRange([product, user, look, footer]);
        ResumeLayout(performLayout: true);
    }

    private static SubhuComboBoxEdit CreateUnits()
    {
        var units = new SubhuComboBoxEdit { Properties = { TextEditStyle = TextEditStyles.DisableTextEditor } };
        units.SetItems([(Id: 1, Name: "Piece"), (Id: 2, Name: "Box"), (Id: 3, Name: "Kilogram")], unit => unit.Name, unit => unit.Id);
        units.SelectedValue = 1;
        return units;
    }

    private static SubhuComboBoxEdit CreateChoice<T>(T[] values, T selected)
        where T : struct, Enum
    {
        var choice = new SubhuComboBoxEdit { Properties = { TextEditStyle = TextEditStyles.DisableTextEditor } };
        choice.SetItems(values, value => value.ToString(), value => value);
        choice.SelectedValue = selected;
        return choice;
    }

    private void AddField(SubhuGroupControl group, int row, string caption, BaseEdit editor, bool isRequired = false, int height = 32)
    {
        var top = 40 + row * RowHeight;
        group.Controls.Add(new SubhuLabel { Text = caption, IsRequired = isRequired, Location = new Point(14, top + 6), TabIndex = _tabIndex++ });
        editor.Bounds = new Rectangle(130, top, 280, height);
        editor.TabIndex = _tabIndex++;
        group.Controls.Add(editor);
    }
}
