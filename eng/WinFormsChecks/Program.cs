using System.ComponentModel;
using System.ComponentModel.Design;
using System.ComponentModel.Design.Serialization;
using System.Drawing.Imaging;
using System.Globalization;
using System.Resources;
using DevExpress.LookAndFeel;
using DevExpress.Utils.Frames;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Subhu.UI.WinForms.Controls;
using Subhu.UI.WinForms.Gallery;

namespace Subhu.UI.WinForms.Checks;

/// <summary>
/// Checks the behavior of the controls and returns the number of failures. With a folder as argument, it also saves pictures
/// of the gallery in each theme.
/// </summary>
internal static class Program
{
    private static int _failures;

    [STAThread]
    private static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        ApplicationConfiguration.Initialize();

        Run("Before Initialize, controls keep the DevExpress defaults", BeforeInitialize);
        Run("A designer saves only what was set", DesignerCode);
        Run("Initialize applies the settings", Initialize);
        Run("Initialize rejects wrong settings", RejectWrongSettings);
        Run("Designer properties have the right defaults", DesignerDefaults);
        Run("Enter moves between editors", EnterNavigation);
        Run("The focus color follows the theme and keeps an own color", FocusColor);
        Run("Entry shortcuts change the case", EntryShortcuts);
        Run("Memo keeps Enter and End", Memo);
        Run("Spin formats without changing the value", Spin);
        Run("Combo box selects by value", Combo);
        Run("Password can be shown and hidden", Password);
        Run("Label, button, panel and group", Others);
        Run("Closed forms are released", Release);
        if (args is [var folder])
        {
            SavePictures(folder);
        }

        Console.WriteLine(_failures == 0 ? "All checks passed." : $"{_failures} failed.");
        return _failures;
    }

    private static void BeforeInitialize()
    {
        using var text = new SubhuTextEdit();
        IsTrue(!SubhuUI.IsInitialized && !text.EnterMoveNextControl, "Enter navigation is off");
        using var form = Show(text);
        IsTrue(!text.Properties.AppearanceFocused.Options.UseBackColor, "no focus color");
    }

    private static void Initialize()
    {
        SubhuUI.Initialize();
        SubhuUI.Initialize();
        AreEqual("WXI", UserLookAndFeel.Default.ActiveSkinName, "skin");
        AreEqual("Calmness", UserLookAndFeel.Default.ActiveSvgPaletteName, "palette");
        AreEqual("Bookman Old Style", WindowsFormsSettings.DefaultFont.Name, "font");
        AreEqual(11f, WindowsFormsSettings.DefaultFont.Size, "font size");
        AreEqual(DevExpress.Utils.DefaultBoolean.True, WindowsFormsSettings.CompactUIMode, "compact");

        SubhuUI.Initialize(options => options.Theme = SubhuTheme.Dark);
        IsTrue(FrameHelper.IsDarkSkin(UserLookAndFeel.Default), "dark skin");
        SubhuUI.Initialize(options => (options.Theme, options.Density) = (SubhuTheme.Light, SubhuDensity.Comfortable));
        AreEqual("Clearness", UserLookAndFeel.Default.ActiveSvgPaletteName, "light palette");
        AreEqual(DevExpress.Utils.DefaultBoolean.False, WindowsFormsSettings.CompactUIMode, "comfortable");
        AreEqual("Bookman Old Style", SubhuUI.Options.FontFamily, "a later call keeps the other settings");

        SubhuUI.Initialize(options => options.FontFamily = "No Such Font 123");
        AreEqual("Segoe UI", WindowsFormsSettings.DefaultFont.Name, "missing font");
        Reset();
    }

    private static void RejectWrongSettings()
    {
        Throws<ArgumentException>(() => SubhuUI.Initialize(options => options.FontSize = 0));
        Throws<ArgumentException>(() => SubhuUI.Initialize(options => options.FontSize = float.NaN));
        Throws<ArgumentException>(() => SubhuUI.Initialize(options => options.FontFamily = " "));
        Throws<ArgumentException>(() => SubhuUI.Initialize(options => options.Theme = (SubhuTheme)99));
        SubhuUI.Options.Theme = SubhuTheme.Dark;
        AreEqual(new SubhuUiOptions(), SubhuUI.Options, "the settings did not change");
    }

    private static void DesignerDefaults()
    {
        Type[] types =
        [
            typeof(SubhuTextEdit), typeof(SubhuMemoEdit), typeof(SubhuPasswordEdit), typeof(SubhuButtonEdit),
            typeof(SubhuComboBoxEdit), typeof(SubhuSpinEdit), typeof(SubhuDateEdit), typeof(SubhuCheckEdit),
            typeof(SubhuButton), typeof(SubhuLabel), typeof(SubhuPanel), typeof(SubhuGroupControl),
        ];
        foreach (var type in types)
        {
            using var control = (Control)Activator.CreateInstance(type)!;
            foreach (PropertyDescriptor property in TypeDescriptor.GetProperties(control))
            {
                if (property.Category == "Subhu UI")
                {
                    IsTrue(property.Description.Length > 0, $"{type.Name}.{property.Name} has a description");
                    IsTrue(
                        property.SerializationVisibility == DesignerSerializationVisibility.Hidden || !property.ShouldSerializeValue(control),
                        $"{type.Name}.{property.Name} is not saved while it has its default");
                }
            }

            IsTrue(TypeDescriptor.GetAttributes(type).Contains(ToolboxItemAttribute.Default), $"{type.Name} is in the toolbox");
        }

        using var panel = new SubhuPanel();
        IsTrue(!TypeDescriptor.GetProperties(panel)["BorderStyle"]!.ShouldSerializeValue(panel), "panel border is not saved");
    }

    private static void DesignerCode()
    {
        using var surface = new DesignSurface(typeof(XtraForm));
        IsTrue(surface.IsLoaded, "the form loads");
        var host = (IDesignerHost)surface.GetService(typeof(IDesignerHost))!;
        Control[] controls =
        [
            Create<SubhuTextEdit>(), Create<SubhuMemoEdit>(),
            Create<SubhuPasswordEdit>(), Create<SubhuButtonEdit>(),
            Create<SubhuComboBoxEdit>(), Create<SubhuSpinEdit>(),
            Create<SubhuDateEdit>(), Create<SubhuCheckEdit>(),
            Create<SubhuButton>(), Create<SubhuLabel>(),
            Create<SubhuPanel>(), Create<SubhuGroupControl>(),
        ];
        host.RootComponent.Site!.Name = "DesignedForm";
        ((Control)host.RootComponent).Controls.AddRange(controls);
        ((Control)host.RootComponent).CreateControl();
        controls.OfType<SubhuTextEdit>().Single().EntryShortcuts = true;
        controls.OfType<SubhuLabel>().Single().IsRequired = true;
        controls.OfType<SubhuButton>().Single().Kind = SubhuButtonKind.Danger;
        var spin = controls.OfType<SubhuSpinEdit>().Single();
        (spin.DecimalPlaces, spin.ThousandsSeparator) = (3, true);
        IsTrue(controls.OfType<SubhuLabel>().Single().ImageOptions.SvgImage is null, "the star is not saved as an image");

        host.AddService(typeof(IResourceService), new ResourceService());

        // Write the code of the form as Visual Studio does. The .NET runtime can no longer load it back by itself.
        var manager = new DesignerSerializationManager(host);
        using var session = manager.CreateSession();
        var serializer = (TypeCodeDomSerializer)manager.GetSerializer(host.RootComponent.GetType(), typeof(TypeCodeDomSerializer))!;
        var type = serializer.Serialize(manager, host.RootComponent, host.Container.Components);
        AreEqual("", string.Join("; ", manager.Errors.Cast<object>()), "errors while saving");
        using var writer = new StringWriter();
        using (var provider = new Microsoft.CSharp.CSharpCodeProvider())
        {
            provider.GenerateCodeFromType(type, writer, new System.CodeDom.Compiler.CodeGeneratorOptions());
        }

        var code = writer.ToString();
        if (Environment.GetEnvironmentVariable("SUBHU_DESIGNER_CODE") is { Length: > 0 } path)
        {
            File.WriteAllText(path, code);
        }
        foreach (var expected in new[] { "EntryShortcuts = true", "IsRequired = true", "SubhuButtonKind.Danger", "DecimalPlaces = 3", "ThousandsSeparator = true" })
        {
            IsTrue(code.Contains(expected, StringComparison.Ordinal), $"'{expected}' is saved");
        }

        // Settings of the framework and pictures that it adds at run time must not get into the code of a form.
        foreach (var unexpected in new[] { "EnterMoveNextControl", "AppearanceFocused", "SvgImage", "DropDownRows", "ButtonPredefines.Glyph" })
        {
            IsTrue(!code.Contains(unexpected, StringComparison.Ordinal), $"'{unexpected}' is not saved");
        }

        T Create<T>()
            where T : Control => (T)host.CreateComponent(typeof(T), "item" + typeof(T).Name);
    }

    private static void EnterNavigation()
    {
        var first = new SubhuTextEdit();
        var disabled = new SubhuTextEdit { Enabled = false };
        var hidden = new SubhuTextEdit { Visible = false };
        var second = new SubhuSpinEdit();
        var combo = new SubhuComboBoxEdit();
        combo.SetItems([1, 2], number => $"Row {number}", number => number);
        var last = new SubhuTextEdit();
        using var form = Show(first, disabled, hidden, second, combo, last);

        first.Focus();
        Keyboard.Press(Keys.Enter);
        IsTrue(second.ContainsFocus, "Enter skips disabled and hidden editors");
        Keyboard.Press(Keys.Enter | Keys.Shift);
        IsTrue(first.ContainsFocus, "Shift+Enter goes back");

        var isValid = false;
        first.Validating += (_, e) => e.Cancel = !isValid;
        first.Text = "x";
        Keyboard.Press(Keys.Enter);
        IsTrue(first.ContainsFocus, "Enter stays on an invalid editor");
        isValid = true;

        combo.Focus();
        combo.ShowPopup();
        Keyboard.Press(Keys.Down);
        Keyboard.Press(Keys.Enter);
        IsTrue(combo.ContainsFocus && !combo.IsPopupOpen, "Enter in an open list only closes it");
        Keyboard.Press(Keys.Enter);
        IsTrue(last.ContainsFocus, "the next Enter moves on");

        first.EnterMoveNextControl = false;
        first.Focus();
        Keyboard.Press(Keys.Enter);
        IsTrue(first.ContainsFocus, "a form can turn it off");
    }

    private static void FocusColor()
    {
        var own = new SubhuTextEdit();
        own.Properties.AppearanceFocused.BackColor = Color.Pink;
        own.Properties.AppearanceFocused.Options.UseBackColor = true;
        var text = new SubhuTextEdit();
        using var form = Show(own, text);

        text.Focus();
        var light = text.Properties.AppearanceFocused.BackColor;
        IsTrue(text.Properties.AppearanceFocused.Options.UseBackColor && light.GetBrightness() > 0.8, "light color");
        own.Focus();
        AreEqual(Color.Pink, own.Properties.AppearanceFocused.BackColor, "own color");

        SubhuUI.Initialize(options => options.Theme = SubhuTheme.Dark);
        text.Focus();
        IsTrue(text.Properties.AppearanceFocused.BackColor.GetBrightness() < 0.3, "dark color");
        own.Focus();
        SubhuUI.Initialize(options => options.EnableFocusAppearance = false);
        text.Focus();
        IsTrue(!text.Properties.AppearanceFocused.Options.UseBackColor, "turned off");
        Reset();
    }

    private static void EntryShortcuts()
    {
        var text = new SubhuTextEdit { EntryShortcuts = true, Text = "raM BAHADUR" };
        var plain = new SubhuTextEdit { Text = "raM" };
        var readOnly = new SubhuTextEdit { EntryShortcuts = true, ReadOnly = true, Text = "raM" };
        using var form = Show(text, plain, readOnly);
        text.Focus();
        AreEqual(text.Text.Length, text.SelectionLength, "selected on entry");
        Keyboard.Press(Keys.Control | Keys.P);
        AreEqual("Ram Bahadur", text.Text, "Ctrl+P");
        Keyboard.Press(Keys.Control | Keys.U);
        AreEqual("RAM BAHADUR", text.Text, "Ctrl+U");
        Keyboard.Press(Keys.Control | Keys.L);
        AreEqual("ram bahadur", text.Text, "Ctrl+L");
        AreEqual(text.Text.Length, text.SelectionStart, "caret at the end");
        Keyboard.Press(Keys.A);
        AreEqual("ram bahadura", text.Text, "typing continues");

        text.Text = "";
        Keyboard.Press(Keys.Space);
        AreEqual("", text.Text, "no leading space");
        Keyboard.Press(Keys.A);
        Keyboard.Press(Keys.Space);
        AreEqual("a ", text.Text, "a later space is typed");

        plain.Focus();
        Keyboard.Press(Keys.Control | Keys.U);
        AreEqual("raM", plain.Text, "off by default");
        readOnly.Focus();
        Keyboard.Press(Keys.Control | Keys.U);
        AreEqual("raM", readOnly.Text, "read-only");
    }

    private static void Memo()
    {
        var memo = new SubhuMemoEdit { EntryShortcuts = true, Text = "one\r\ntwo", Height = 80 };
        using var form = Show(memo, new SubhuTextEdit());
        memo.Focus();
        AreEqual(memo.Text.Length, memo.SelectionLength, "selected on entry");
        Keyboard.Press(Keys.End);
        AreEqual((memo.Text.Length, 0), (memo.SelectionStart, memo.SelectionLength), "End goes to the end of the text");
        Keyboard.Press(Keys.Enter);
        IsTrue(memo.ContainsFocus, "Enter stays");
        AreEqual("one\r\ntwo\r\n", memo.Text, "Enter starts a new line");
    }

    private static void Spin()
    {
        var spin = new SubhuSpinEdit { DecimalPlaces = 2, Value = 1234.567m };
        var other = new SubhuTextEdit();
        using var form = Show(spin, other);
        other.Focus();
        AreEqual("1234.57", spin.Text, "shown with two decimals");
        AreEqual(1234.567m, spin.Value, "the value is not rounded");
        spin.ThousandsSeparator = true;
        AreEqual((2, "1,234.57"), (spin.DecimalPlaces, spin.Text), "group separators");
        spin.Focus();
        other.Focus();
        AreEqual(1234.567m, spin.Value, "a visit does not round the value");

        spin.Value = 0;
        AreEqual("0.00", spin.Text, "zero");
        spin.BlankWhenZero = true;
        AreEqual("", spin.Text, "zero as empty");
        AreEqual(0m, spin.Value, "still zero");
        IsTrue(spin.EditValue is not null, "zero is not changed to null");

        spin.DecimalPlaces = 0;
        AreEqual((0, true, false), (spin.DecimalPlaces, spin.ThousandsSeparator, spin.Properties.IsFloatValue), "whole numbers");
        Throws<ArgumentOutOfRangeException>(() => spin.DecimalPlaces = -1);

        spin.DecimalPlaces = 2;
        spin.Focus();
        spin.SelectAll();
        foreach (var key in new[] { Keys.D1, Keys.D2, Keys.OemPeriod, Keys.D5 })
        {
            Keyboard.Press(key);
        }

        other.Focus();
        AreEqual(12.5m, spin.Value, "typed value");
    }

    private static void Combo()
    {
        var combo = new SubhuComboBoxEdit { Properties = { TextEditStyle = TextEditStyles.DisableTextEditor } };
        var typing = new SubhuComboBoxEdit();
        combo.SetItems([(1, "Piece"), (2, "Box")], unit => unit.Item2, unit => unit.Item1);
        using var form = Show(combo, typing);
        IsTrue(combo.SelectedValue is null && combo.Text == "", "nothing is selected at first");
        combo.SelectedValue = 2L;
        AreEqual(("Box", 2), (combo.Text, combo.SelectedValue), "long finds int");
        combo.SelectedValue = 99;
        IsTrue(combo.SelectedValue is null && combo.Text == "", "an unknown value clears the selection");
        combo.SelectedValue = DBNull.Value;
        IsTrue(combo.SelectedValue is null, "DBNull");

        var row = new Row { UnitId = 1 };
        combo.DataBindings.Add(nameof(combo.SelectedValue), row, nameof(Row.UnitId), formattingEnabled: true, DataSourceUpdateMode.OnPropertyChanged);
        AreEqual("Piece", combo.Text, "binding reads");
        combo.SelectedIndex = 1;
        AreEqual(2, row.UnitId, "binding writes");

        combo.Focus();
        Keyboard.Press(Keys.Space);
        IsTrue(combo.IsPopupOpen, "Space opens the list");
        Keyboard.Press(Keys.Space);
        IsTrue(!combo.IsPopupOpen, "Space closes the list");
        typing.Focus();
        Keyboard.Press(Keys.A);
        Keyboard.Press(Keys.Space);
        AreEqual("a ", typing.Text, "Space is typed when the text can be edited");
        Throws<InvalidOperationException>(() => combo.SetItems(new[] { 1 }, _ => throw new InvalidOperationException(), id => id));
        AreEqual(2, combo.Properties.Items.Count, "old rows stay after an error");
    }

    private static void Password()
    {
        var password = new SubhuPasswordEdit { Text = "secret" };
        using var form = Show(password, new SubhuTextEdit());
        AreEqual(1, password.Properties.Buttons.Count, "one button");
        IsTrue(password.Properties.PasswordChar != '\0' && !password.Properties.UseSystemPasswordChar, "hidden");
        password.PerformClick(password.Properties.Buttons[0]);
        IsTrue(password.PasswordVisible && password.Properties.PasswordChar == '\0', "the button shows it");
        password.PerformClick(password.Properties.Buttons[0]);
        IsTrue(!password.PasswordVisible, "the button hides it");
        password.Focus();
        password.SelectAll();
        Keyboard.Press(Keys.A);
        AreEqual("a", password.EditValue as string, "typing");

        // The designer saves the default button of DevExpress like this.
        var designed = new SubhuPasswordEdit();
        designed.Properties.Buttons.AddRange([new EditorButton()]);
        using var second = Show(designed);
        AreEqual((1, ButtonPredefines.Glyph), (designed.Properties.Buttons.Count, designed.Properties.Buttons[0].Kind), "one button in a designed form");
    }

    private static void Others()
    {
        var label = new SubhuLabel { Text = "&Name" };
        var button = new SubhuButton { Text = "Save", Kind = SubhuButtonKind.Primary };
        var panel = new SubhuPanel();
        using var form = Show(label, button, panel, new SubhuGroupControl { Text = "Group" });
        var width = label.Width;
        label.IsRequired = true;
        IsTrue(label.Width > width && label.ImageOptions.SvgImage is not null, "the label makes room for the star");
        label.IsRequired = false;
        AreEqual(width, label.Width, "the star is gone");
        IsTrue(button.Appearance.Options.UseBackColor, "primary has a color");
        button.Kind = SubhuButtonKind.Secondary;
        IsTrue(!button.Appearance.Options.UseBackColor, "secondary uses the skin");
        AreEqual(BorderStyles.NoBorder, panel.BorderStyle, "panel border");
    }

    private static void Release()
    {
        var references = CreateAndClose();
        for (var i = 0; i < 5; i++)
        {
            Application.DoEvents();
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        // DevExpress keeps the last form for a moment, so one may be left.
        var alive = references.Count(reference => reference.IsAlive);
        IsTrue(alive <= 1, $"{alive} of {references.Count} forms are still in memory");
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static List<WeakReference> CreateAndClose()
    {
        List<WeakReference> references = [];
        for (var i = 0; i < 10; i++)
        {
            using var form = new GalleryForm { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 0), ShowInTaskbar = false };
            form.Show();
            Application.DoEvents();
            form.Close();
            references.Add(new WeakReference(form));
        }

        return references;
    }

    private static void SavePictures(string folder)
    {
        Directory.CreateDirectory(folder);
        foreach (var theme in Enum.GetValues<SubhuTheme>())
        {
            foreach (var density in Enum.GetValues<SubhuDensity>())
            {
                SubhuUI.Initialize(options => (options.Theme, options.Density) = (theme, density));
                using var form = new GalleryForm { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 0), ShowInTaskbar = false };
                form.Show();
                Application.DoEvents();
                using var picture = new Bitmap(form.Width, form.Height);
                form.DrawToBitmap(picture, new Rectangle(Point.Empty, form.Size));
                picture.Save(Path.Combine(folder, $"{theme}-{density}.png"), ImageFormat.Png);
            }
        }
    }

    private static void Reset() => SubhuUI.Initialize(options =>
    {
        var defaults = new SubhuUiOptions();
        options.Theme = defaults.Theme;
        options.Density = defaults.Density;
        options.FontFamily = defaults.FontFamily;
        options.EnableFocusAppearance = defaults.EnableFocusAppearance;
    });

    /// <summary>Shows the controls below each other in a form outside the screen.</summary>
    private static XtraForm Show(params Control[] controls)
    {
        var form = new XtraForm { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 0), Size = new Size(400, 600), ShowInTaskbar = false };
        for (var i = 0; i < controls.Length; i++)
        {
            controls[i].Location = new Point(10, 10 + i * 60);
            controls[i].TabIndex = i;
            form.Controls.Add(controls[i]);
        }

        form.Show();
        Application.DoEvents();
        return form;
    }

    private static void Run(string name, Action check)
    {
        try
        {
            check();
            Console.WriteLine($"ok    {name}");
        }
        catch (Exception exception)
        {
            _failures++;
            Console.WriteLine($"FAIL  {name}: {exception.Message}");
        }
    }

    private static void IsTrue(bool condition, string what)
    {
        if (!condition)
        {
            throw new InvalidOperationException(what);
        }
    }

    private static void AreEqual<T>(T expected, T actual, string what) =>
        IsTrue(EqualityComparer<T>.Default.Equals(expected, actual), $"{what}: expected '{expected}', got '{actual}'");

    private static void Throws<T>(Action action)
        where T : Exception
    {
        try
        {
            action();
        }
        catch (T)
        {
            return;
        }

        throw new InvalidOperationException($"{typeof(T).Name} was not thrown");
    }

    /// <summary>Writes the resources of a form in the format of Visual Studio, but keeps nothing.</summary>
    private sealed class ResourceService : IResourceService
    {
        public IResourceReader? GetResourceReader(CultureInfo info) => null;

        public IResourceWriter GetResourceWriter(CultureInfo info) => new ResXResourceWriter(new StringWriter());
    }

    private sealed class Row
    {
        public int? UnitId { get; set; }
    }
}
