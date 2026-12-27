using System.ComponentModel;
using System.ComponentModel.Design;
using System.ComponentModel.Design.Serialization;
using System.Diagnostics;
using System.Drawing.Imaging;
using System.Globalization;
using System.Resources;
using Subhu.UI.WinForms.Gallery;

namespace Subhu.UI.WinForms.Checks;

/// <summary>
/// Checks the behavior of the controls and returns the number of failures. With a folder as argument, it also saves pictures
/// of the gallery in each palette and density. The checks run on their own desktop, the pictures are taken on the normal one.
/// </summary>
internal static partial class Program
{
    // The first call of SubhuUI.Initialize and the font cannot be undone, so these cases have their own process.
    private const string WithoutInitialize = "--without-initialize";
    private const string MissingFont = "--missing-font";

    // This one only takes long.
    private const string Memory = "--memory";
    private const string Grid = "--grid";

    private static readonly Type[] ControlTypes =
    [
        .. typeof(SubhuUI).Assembly.GetExportedTypes().Concat(typeof(SubhuDataGrid).Assembly.GetExportedTypes())
            .Where(type => type.IsAssignableTo(typeof(Control)) && !type.IsAssignableTo(typeof(Form)) && !type.IsAbstract && type.GetConstructor(Type.EmptyTypes) is not null),
    ];

    private static int _failures;

    [STAThread]
    private static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        ApplicationConfiguration.Initialize();
        if (!OwnDesktop.IsActive)
        {
            var isPart = args is [WithoutInitialize or MissingFont or Memory or Grid];
            var failures = OwnDesktop.Run(isPart ? args[0] : "");
            if (!isPart && args is [var folder])
            {
                // Windows composes only the desktop that is shown.
                SavePictures(folder);
            }

            return failures;
        }

        if (args is [WithoutInitialize])
        {
            Run("Without Initialize, Enter and the focus color stay as in Windows", BeforeInitialize);
            Run("The font cannot change after the first window", LateFont);
            Run("A designer saves only what was set", DesignerCode);
            return _failures;
        }

        if (args is [MissingFont])
        {
            Run("A missing font becomes Segoe UI", ReplaceMissingFont);
            return _failures;
        }

        if (args is [Memory])
        {
            SubhuUI.Initialize();
            Run("Closed forms are released", Release);
            return _failures;
        }

        if (args is [Grid])
        {
            SubhuUI.Initialize();
            RunGridChecks();
            return _failures;
        }

        Process[] others = [Start(WithoutInitialize), Start(MissingFont), Start(Memory), Start(Grid)];
        Run("Initialize applies the settings", Initialize);
        Run("Initialize rejects wrong settings", RejectWrongSettings);
        Run("Designer properties have the right defaults", DesignerDefaults);
        Run("Enter moves between controls", EnterNavigation);
        Run("The focus color follows the palette", FocusColor);
        Run("Entry shortcuts change the case", EntryShortcuts);
        Run("Text area keeps Enter", TextArea);
        Run("The hint stays until something is typed", Hint);
        Run("A long list opens with its selection", LongList);
        Run("Numbers are formatted without changing the value", Numbers);
        Run("Combo box selects by value", Combo);
        Run("Password can be shown and hidden", Password);
        Run("Label, panel and group box", Others);
        Run("Lookup finds and selects rows", Lookup);
        Run("Lookup window searches while typing", LookupWindow);
        Run("Lookup survives slow and failing searches", LookupErrors);
        Run("A form checks all its editors", FormValidation);
        Run("Form, tabs and menus follow the palette", FormColors);
        Run("Tabs change with keys and the mouse", Tabs);
        foreach (var other in others)
        {
            Console.Write(other.StandardOutput.ReadToEnd());
            other.WaitForExit();
            _failures += other.ExitCode;
            other.Dispose();
        }

        Console.WriteLine(_failures == 0 ? "All checks passed." : $"{_failures} failed.");
        return _failures;

        static Process Start(string argument) =>
            Process.Start(new ProcessStartInfo(Environment.ProcessPath!, argument) { RedirectStandardOutput = true })!;
    }

    private static void ReplaceMissingFont()
    {
        SubhuUI.Initialize(options => options.FontFamily = "No Such Font 123");
        AreEqual("Segoe UI", Control.DefaultFont.Name, "font");
    }

    private static void BeforeInitialize()
    {
        var text = new SubhuTextBox();
        var save = new SubhuButton();
        var clicks = 0;
        save.Click += (_, _) => clicks++;
        using var form = Show(text, save);
        form.AcceptButton = save;
        text.Focus();
        WindowDriver.Press(Keys.Enter);
        IsTrue(!SubhuUI.IsInitialized && clicks == 1 && text.ContainsFocus, "Enter presses the default button");
        AreEqual(Color.White.ToArgb(), InnerOf(text).BackColor.ToArgb(), "no focus color");
    }

    private static void LateFont()
    {
        Throws<InvalidOperationException>(() => SubhuUI.Initialize(options => options.Palette = SubhuPalette.Dark));
        IsTrue(!SubhuUI.IsInitialized && SubhuTheme.Palette == SubhuPalette.Light, "nothing changed");
    }

    private static void Initialize()
    {
        SubhuUI.Initialize();
        var isInstalled = FontFamily.Families.Any(family => family.Name == "Bookman Old Style");
        AreEqual((isInstalled ? "Bookman Old Style" : "Segoe UI", 11f), (Control.DefaultFont.Name, Control.DefaultFont.Size), "font");
        AreEqual((SubhuPalette.Light, SubhuDensity.Compact), (SubhuTheme.Palette, SubhuTheme.Density), "theme");

        var text = new SubhuTextBox();
        using var form = Show(text);
        var height = text.Height;
        SubhuUI.Initialize(options => (options.Palette, options.Density) = (SubhuPalette.Dark, SubhuDensity.Comfortable));
        IsTrue(text.Height > height && InnerOf(text).BackColor.GetBrightness() < 0.3, "an open form follows");
        Throws<InvalidOperationException>(() => SubhuUI.Initialize(options => (options.FontSize, options.Palette) = (20, SubhuPalette.Light)));
        AreEqual((11f, true), (SubhuUI.Options.FontSize, SubhuTheme.Palette.IsDark), "a late font changes nothing");
        Reset();
    }

    private static void RejectWrongSettings()
    {
        Throws<ArgumentException>(() => SubhuUI.Initialize(options => options.FontSize = 0));
        Throws<ArgumentException>(() => SubhuUI.Initialize(options => options.FontSize = float.NaN));
        Throws<ArgumentException>(() => SubhuUI.Initialize(options => options.FontFamily = " "));
        Throws<ArgumentException>(() => SubhuUI.Initialize(options => options.Density = (SubhuDensity)99));
        Throws<ArgumentException>(() => SubhuUI.Initialize(options => options.Palette = null!));
        SubhuUI.Options.Palette = SubhuPalette.Dark;
        AreEqual(new SubhuUiOptions(), SubhuUI.Options, "the settings did not change");
    }

    private static void DesignerDefaults()
    {
        foreach (var type in ControlTypes)
        {
            using var control = (Control)Activator.CreateInstance(type)!;
            foreach (PropertyDescriptor property in TypeDescriptor.GetProperties(control))
            {
                if (property.ComponentType.Assembly == type.Assembly && property.IsBrowsable)
                {
                    IsTrue(
                        property.SerializationVisibility == DesignerSerializationVisibility.Hidden || !property.ShouldSerializeValue(control),
                        $"{type.Name}.{property.Name} is not saved while it has its default");
                }
            }

            IsTrue(TypeDescriptor.GetAttributes(type).Contains(ToolboxItemAttribute.Default), $"{type.Name} is in the toolbox");
        }
    }

    private static void DesignerCode()
    {
        using var surface = new DesignSurface(typeof(Form));
        IsTrue(surface.IsLoaded, "the form loads");
        var host = (IDesignerHost)surface.GetService(typeof(IDesignerHost))!;
        Control[] controls = [.. ControlTypes.Select(type => (Control)host.CreateComponent(type, "item" + type.Name))];
        host.RootComponent.Site!.Name = "DesignedForm";
        var form = (Control)host.RootComponent;
        form.Controls.AddRange([.. controls.Where(control => control is not ToolStripDropDown)]);
        form.CreateControl();
        foreach (var control in controls)
        {
            control.CreateControl();
            _ = control.Handle; // The theme is applied when the window is created.
        }

        Find<SubhuTextBox>().EntryShortcuts = true;
        Find<SubhuTextBox>().ErrorText = "Linked error";
        Find<SubhuValidationMessage>().Editor = Find<SubhuTextBox>();
        Find<SubhuLabel>().IsRequired = true;
        Find<SubhuButton>().Kind = SubhuButtonKind.Danger;
        Find<SubhuPanel>().HasOutline = true;
        Find<SubhuDataGrid>().ShowFilterRow = true;
        Find<SubhuPasswordBox>().Text = "top-secret";
        var number = Find<SubhuNumericBox>();
        (number.DecimalPlaces, number.BlankWhenZero) = (3, true);

        host.AddService(typeof(IResourceService), new ResourceService());

        // Write the code of the form as Visual Studio does.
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

        AreEqual(1, code.Split("\"Linked error\"").Length - 1, "times that the error of an editor is saved");

        foreach (var expected in new[] { "EntryShortcuts = true", "IsRequired = true", "SubhuButtonKind.Danger", "HasOutline = true", "ShowFilterRow = true", "DecimalPlaces = 3", "BlankWhenZero = true" })
        {
            IsTrue(code.Contains(expected, StringComparison.Ordinal), $"'{expected}' is saved");
        }

        // What the controls set for themselves must not get into the code of a form.
        foreach (var unexpected in new[] { "BackColor", "ForeColor", ".Padding =", "UseVisualStyleBackColor", "Renderer", "RenderMode", ".Font =", "SelectedKey", "ItemHeight", "DrawMode", "FlatStyle", "top-secret", "PasswordVisible", "SelectedValue" })
        {
            IsTrue(!code.Contains(unexpected, StringComparison.Ordinal), $"'{unexpected}' is not saved");
        }

        T Find<T>()
            where T : Control => (T)controls.Single(control => control.GetType() == typeof(T));
    }

    private static void EnterNavigation()
    {
        var first = new SubhuTextBox();
        var disabled = new SubhuTextBox { Enabled = false };
        var hidden = new SubhuTextBox { Visible = false };
        var number = new SubhuNumericBox();
        var combo = new SubhuComboBox();
        combo.SetItems([1, 2], value => $"Row {value}", value => value);
        var check = new SubhuCheckBox { Text = "Check" };
        var list = new SubhuListBox { Height = 40 };
        var last = new SubhuAutoComplete { Suggestions = ["abc", "abd"] };
        var save = new SubhuButton { Text = "Save" };
        using var form = Show(first, disabled, hidden, number, combo, check, list, last, save);
        var clicks = 0;
        save.Click += (_, _) => clicks++;
        form.AcceptButton = save;

        first.Focus();
        WindowDriver.Press(Keys.Enter);
        IsTrue(number.ContainsFocus, "Enter skips disabled and hidden editors");
        WindowDriver.Press(Keys.Enter | Keys.Shift);
        IsTrue(first.ContainsFocus, "Shift+Enter goes back");

        var isValid = false;
        first.Validating += (_, e) => e.Cancel = !isValid;
        WindowDriver.Press(Keys.Enter);
        IsTrue(first.ContainsFocus, "Enter stays on an invalid editor");
        isValid = true;

        number.Focus();
        WindowDriver.Press(Keys.D7);
        WindowDriver.Press(Keys.Enter);
        IsTrue(combo.ContainsFocus && number.Value == 7, "Enter accepts the number and moves on");
        combo.DroppedDown = true;
        WindowDriver.Press(Keys.Down);
        WindowDriver.Press(Keys.Enter);
        IsTrue(combo.ContainsFocus && !combo.DroppedDown && combo.SelectedIndex == 0, "Enter in an open list only closes it");
        WindowDriver.Press(Keys.Enter);
        IsTrue(check.ContainsFocus, "the next Enter moves on");
        WindowDriver.Press(Keys.Enter);
        IsTrue(list.ContainsFocus && !check.Checked, "check box");
        WindowDriver.Press(Keys.Enter);
        IsTrue(last.ContainsFocus, "list box");

        WindowDriver.Press(Keys.A);
        WindowDriver.Press(Keys.Down);
        WindowDriver.Press(Keys.Enter);
        AreEqual((true, "abc"), (last.ContainsFocus, last.Text), "Enter picks a suggestion and stays");
        WindowDriver.Press(Keys.Enter);
        IsTrue(save.Focused && clicks == 0, "the button gets the focus first");
        WindowDriver.Press(Keys.Enter);
        AreEqual(1, clicks, "Enter presses the focused button");

        SubhuUI.SetKeyboardNavigation(form, false);
        first.Focus();
        WindowDriver.Press(Keys.Enter);
        IsTrue(first.ContainsFocus && clicks == 2, "a form can turn it off");
        SubhuUI.SetKeyboardNavigation(first, true);
        WindowDriver.Press(Keys.Enter);
        IsTrue(number.ContainsFocus, "the nearest choice wins");
    }

    private static void FocusColor()
    {
        var text = new SubhuTextBox();
        var combo = new SubhuComboBox();
        var readOnly = new SubhuTextBox { ReadOnly = true };
        using var form = Show(text, combo, readOnly);
        var plain = combo.BackColor;

        text.Focus();
        var light = InnerOf(text).BackColor;
        IsTrue(light != plain && light.GetBrightness() > 0.8, "light color");
        combo.Focus();
        AreEqual((light, plain), (combo.BackColor, InnerOf(text).BackColor), "the color moves with the focus");
        SubhuUI.Initialize(options => options.Palette = SubhuPalette.Dark);
        IsTrue(combo.BackColor.GetBrightness() < 0.3, "dark color");
        SubhuUI.Initialize(options => options.EnableFocusAppearance = false);
        AreEqual(InnerOf(text).BackColor, combo.BackColor, "turned off");
        Reset();

        var before = InnerOf(readOnly).BackColor;
        readOnly.Focus();
        AreEqual(before, InnerOf(readOnly).BackColor, "read-only editors are not tinted");
    }

    private static void EntryShortcuts()
    {
        var text = new SubhuTextBox { EntryShortcuts = true, Text = "raM BAHADUR" };
        var plain = new SubhuTextBox { Text = "raM" };
        var readOnly = new SubhuTextBox { EntryShortcuts = true, ReadOnly = true, Text = "raM" };
        using var form = Show(text, plain, readOnly);
        text.Focus();
        AreEqual(text.Text.Length, InnerOf(text).SelectionLength, "selected on entry");
        WindowDriver.Press(Keys.Control | Keys.P);
        AreEqual("Ram Bahadur", text.Text, "Ctrl+P");
        WindowDriver.Press(Keys.Control | Keys.U);
        AreEqual("RAM BAHADUR", text.Text, "Ctrl+U");
        WindowDriver.Press(Keys.Control | Keys.L);
        AreEqual("ram bahadur", text.Text, "Ctrl+L");
        AreEqual(text.Text.Length, InnerOf(text).SelectionStart, "caret at the end");
        WindowDriver.Press(Keys.A);
        AreEqual("ram bahadura", text.Text, "typing continues");

        text.Text = "";
        WindowDriver.Press(Keys.Space);
        AreEqual("", text.Text, "no leading space");
        WindowDriver.Press(Keys.A);
        WindowDriver.Press(Keys.Space);
        AreEqual("a ", text.Text, "a later space is typed");
        text.SelectAll();
        WindowDriver.Press(Keys.Space);
        AreEqual("a ", text.Text, "a space does not replace the whole text");

        plain.Focus();
        WindowDriver.Press(Keys.Control | Keys.U);
        AreEqual("raM", plain.Text, "off by default");
        readOnly.Focus();
        WindowDriver.Press(Keys.Control | Keys.U);
        AreEqual("raM", readOnly.Text, "read-only");
    }

    private static void Hint()
    {
        foreach (var palette in new[] { SubhuPalette.Light, SubhuPalette.Dark })
        {
            // The focus tint would change the colors at the edges of the letters.
            SubhuUI.Initialize(options => (options.Palette, options.EnableFocusAppearance) = (palette, false));
            var cases =
                from direction in new[] { RightToLeft.No, RightToLeft.Yes }
                from alignment in Enum.GetValues<HorizontalAlignment>()
                select (direction, alignment);
            foreach (var (direction, alignment) in cases)
            {
                var text = new SubhuTextBox { PlaceholderText = "Company name", TextAlign = alignment };
                var area = new SubhuTextArea { PlaceholderText = "Notes" };
                var other = new SubhuButton { Text = "Other" };
                using var form = Show(text, area, other);
                form.Location = Point.Empty; // Windows paints only what is on the screen.
                form.RightToLeft = direction;
                foreach (var editor in new SubhuTextBoxBase[] { text, area })
                {
                    other.Focus();
                    var expected = HintPixels(editor, palette.TextMuted);
                    IsTrue(expected.Count > 5, $"the hint has the color of the palette without the focus ({expected.Count} points)");
                    editor.Focus();
                    IsTrue(HintPixels(editor, palette.TextMuted).SetEquals(expected), $"the hint is the same with the focus ({alignment}, right to left: {direction})");

                    WindowDriver.Press(Keys.I);
                    IsTrue(HintPixels(editor, palette.TextMuted).Count < expected.Count / 2, "typing removes the hint");
                    WindowDriver.Press(Keys.Back);
                    IsTrue(HintPixels(editor, palette.TextMuted).SetEquals(expected), "an empty editor shows it again");
                }
            }
        }

        SubhuUI.Initialize(options => (options.Palette, options.EnableFocusAppearance) = (SubhuPalette.Light, true));
    }

    /// <summary>The points that have the color of the hint.</summary>
    private static HashSet<Point> HintPixels(Control editor, SubhuColor hint)
    {
        using var picture = WindowDriver.Copy(InnerOf(editor));
        var result = new HashSet<Point>();
        for (var y = 0; y < picture.Height; y++)
        {
            for (var x = 0; x < picture.Width; x++)
            {
                var color = picture.GetPixel(x, y);
                if (Math.Abs(color.R - hint.R) < 12 && Math.Abs(color.G - hint.G) < 12 && Math.Abs(color.B - hint.B) < 12)
                {
                    result.Add(new Point(x, y));
                }
            }
        }

        return result;
    }

    private static void LongList()
    {
        var list = new SubhuListBox { Height = 200 };
        var hidden = new SubhuListBox { Visible = false };
        var rows = Enumerable.Range(0, 2000).Select(row => (object)$"Row {row}").ToArray();
        list.Items.AddRange(rows);
        hidden.Items.AddRange(rows);
        list.SelectedIndex = 1500;
        using var form = Show(list, hidden);
        form.Location = Point.Empty;
        _ = hidden.Handle;
        IsTrue(!hidden.Visible, "a hidden list stays hidden");
        AreEqual((2000, 1500), (list.Items.Count, list.SelectedIndex), "rows and selection");
        IsTrue(list.TopIndex is > 1400 and <= 1500, "the selected row is in view");
        list.Focus();
        WindowDriver.Press(Keys.Down);
        AreEqual("Row 1501", list.Text, "arrow keys");

        // A list that gets its window in a form that is already open must paint itself.
        var added = new SubhuListBox { Location = new Point(10, 300), Size = new Size(200, 100) };
        added.Items.AddRange(rows);
        added.SelectedIndex = 0;
        form.Controls.Add(added);
        Application.DoEvents();
        using var picture = WindowDriver.Copy(added);
        AreEqual(SubhuTheme.Palette.AccentSubtle.ToString(), SubhuColor.Parse(ColorTranslator.ToHtml(picture.GetPixel(150, 5))).ToString(), "the selected row is painted");
    }

    private static void TextArea()
    {
        var notes = new SubhuTextArea { EntryShortcuts = true, Text = "one\r\ntwo" };
        using var form = Show(notes, new SubhuTextBox());
        notes.Focus();
        AreEqual(notes.Text.Length, InnerOf(notes).SelectionLength, "selected on entry");
        WindowDriver.Press(Keys.End);
        AreEqual((notes.Text.Length, 0), (InnerOf(notes).SelectionStart, InnerOf(notes).SelectionLength), "End goes to the end of the text");
        WindowDriver.Press(Keys.Enter);
        IsTrue(notes.ContainsFocus, "Enter stays");
        AreEqual("one\r\ntwo\r\n", notes.Text, "Enter starts a new line");
    }

    private static void Numbers()
    {
        var number = new SubhuNumericBox { DecimalPlaces = 2, Value = 1234.567m };
        var other = new SubhuTextBox();
        using var form = Show(other, number);
        AreEqual(("1234.57", 1234.567m), (number.Text, number.Value), "shown with two decimals, not rounded");
        number.ThousandsSeparator = true;
        AreEqual("1,234.57", number.Text, "group separators");
        number.Focus();
        other.Focus();
        AreEqual(1234.567m, number.Value, "a visit does not round the value");

        number.Value = 0;
        AreEqual("0.00", number.Text, "zero");
        number.BlankWhenZero = true;
        AreEqual(("", 0m), (number.Text, number.Value), "zero as empty is still zero");
        number.Focus();
        AreEqual(("0.00", 4), (number.Text, InnerOf(number).SelectionLength), "the zero is shown and selected on entry");
        other.Focus();
        AreEqual(("", 0m), (number.Text, number.Value), "a visit keeps the zero");

        number.Focus();
        TypeKeys(Keys.D1, Keys.D2, Keys.OemPeriod, Keys.D5);
        other.Focus();
        AreEqual(("12.50", 12.5m), (number.Text, number.Value), "typed value");
        number.Focus();
        TypeKeys(Keys.D0);
        other.Focus();
        AreEqual(("", 0m), (number.Text, number.Value), "typed zero");
        number.Focus();
        TypeKeys(Keys.Back);
        other.Focus();
        IsTrue(number.Value is null, "empty is null, not zero");

        number.Focus();
        TypeKeys(Keys.X);
        other.Focus();
        IsTrue(number.Text == "x" && number.ActiveError.Length > 0, "wrong text stays with an error");
        number.Focus();
        AreEqual("x", number.Text, "wrong text is still there on return");
    }

    private static void Combo()
    {
        var combo = new SubhuComboBox();
        var typing = new SubhuComboBox { DropDownStyle = ComboBoxStyle.DropDown };
        combo.SetItems([(1, "Piece"), (2, "Box")], unit => unit.Item2, unit => unit.Item1);
        using var form = Show(combo, typing);
        IsTrue(combo.SelectedValue is null && combo.Text == "", "nothing is selected at first");
        combo.SelectedValue = 2L;
        AreEqual(("Box", 2), (combo.Text, combo.SelectedValue), "long finds int");
        combo.SelectedValue = 99;
        IsTrue(combo.SelectedValue is null && combo.Text == "", "an unknown value clears the selection");
        combo.SelectedValue = 1;
        combo.SelectedValue = DBNull.Value;
        IsTrue(combo.SelectedValue is null, "DBNull");

        var row = new Row { UnitId = 1 };
        combo.DataBindings.Add(nameof(combo.SelectedValue), row, nameof(Row.UnitId), formattingEnabled: true, DataSourceUpdateMode.OnPropertyChanged);
        AreEqual("Piece", combo.Text, "binding reads");
        combo.SelectedIndex = 1;
        AreEqual(2, row.UnitId, "binding writes");

        combo.Focus();
        WindowDriver.Press(Keys.Space);
        IsTrue(combo.DroppedDown, "Space opens the list");
        WindowDriver.Press(Keys.Space);
        IsTrue(!combo.DroppedDown, "Space closes the list");
        typing.Focus();
        TypeKeys(Keys.A, Keys.Space);
        AreEqual("a ", typing.Text, "Space is typed when the text can be edited");
        Throws<InvalidOperationException>(() => combo.SetItems(new[] { 1 }, _ => throw new InvalidOperationException(), id => id));
        AreEqual(2, combo.Items.Count, "old rows stay after an error");

        typing.SetItems(["a", "A"], text => text, text => text);
        typing.SelectedValue = "A";
        AreEqual(1, typing.SelectedIndex, "an exact text wins");

        // Binding a list as with the standard control.
        typing.ValueMember = nameof(Unit.Id);
        typing.DisplayMember = nameof(Unit.Name);
        typing.DataSource = new Unit[] { new(1, "Piece"), new(2, "Box") };
        typing.SelectedValue = 2m;
        AreEqual(("Box", 2), (typing.Text, typing.SelectedValue), "data source");
        typing.SelectedValue = null;
        IsTrue(typing.SelectedIndex == -1, "null with a data source");
        typing.SetItems([5], id => $"Row {id}", id => id);
        typing.SelectedValue = 5;
        AreEqual("Row 5", typing.Text, "SetItems after a data source");
    }

    private static void Password()
    {
        var password = new SubhuPasswordBox { Text = "secret" };
        using var form = Show(password, new SubhuTextBox());
        password.Focus();
        var inner = (TextBox)InnerOf(password);
        IsTrue(!password.PasswordVisible && inner.PasswordChar != '\0', "hidden");
        inner.Select(3, 0);
        var window = inner.Handle;
        WindowDriver.Press(Keys.Alt | Keys.F8);
        AreEqual((true, "secret", 3), (password.PasswordVisible, password.Text, inner.SelectionStart), "Alt+F8 shows it and keeps the caret");
        WindowDriver.Press(Keys.Alt | Keys.F8);
        IsTrue(!password.PasswordVisible && inner.Handle == window, "Alt+F8 hides it");
        WindowDriver.Click(password, new Point(password.Width - password.LogicalToDeviceUnits(12), password.Height / 2));
        IsTrue(password.PasswordVisible, "the eye button shows it");
        password.SelectAll();
        WindowDriver.Press(Keys.A);
        AreEqual("a", password.Text, "typing");
    }

    private static void Others()
    {
        var label = new SubhuLabel { Text = "&Name" };
        var inPanel = new Label();
        var panel = new SubhuPanel { Controls = { inPanel } };
        var inGroup = new Label { Dock = DockStyle.Fill };
        var group = new SubhuGroupBox { Text = "Group", Controls = { inGroup } };
        using var form = Show(label, panel, group);
        var width = label.Width;
        label.IsRequired = true;
        IsTrue(label.Width > width, "the label makes room for the star");
        label.IsRequired = false;
        AreEqual(width, label.Width, "the star is gone");

        AreEqual(form.BackColor, inPanel.BackColor, "a plain panel has the color of the form");
        var changes = 0;
        inPanel.BackColorChanged += (_, _) => changes++;
        panel.HasOutline = true;
        IsTrue(inPanel.BackColor != form.BackColor && changes == 1, "an outlined panel gives its color to its controls");
        SubhuUI.Initialize(options => options.Palette = SubhuPalette.Dark);
        IsTrue(changes == 2 && inPanel.BackColor.GetBrightness() < 0.3 && inPanel.ForeColor.GetBrightness() > 0.7, "dark panel");
        IsTrue(inGroup.BackColor.GetBrightness() < 0.3 && inGroup.ForeColor.GetBrightness() > 0.7, "dark group box");
        Reset();

        IsTrue(inGroup.Top >= group.Font.Height + 4, "the content is below the caption");
        var top = inGroup.Top;
        group.Text = "";
        IsTrue(inGroup.Top < top, "no caption bar without a text");
        group.Text = "Group";
        inGroup.Dock = DockStyle.None;
        inGroup.SetBounds(10, 60, 50, 40);
        group.AutoSize = true;
        IsTrue(group.Height >= inGroup.Bottom, "AutoSize fits the content");

        var notes = new SubhuTextArea { Dock = DockStyle.Top, Height = 90 };
        var docked = new SubhuGroupBox { Text = "Group", AutoSize = true, Controls = { notes } };
        using var second = Show(docked);
        AreEqual(notes.Bottom + docked.Padding.Bottom, docked.Height, "AutoSize fits docked content");
    }

    private static void Lookup()
    {
        var customer = new SubhuLookupBox { Source = Customers() };
        var next = new SubhuTextBox();
        using var form = Show(customer, next);
        var changes = 0;
        customer.SelectionChanged += (_, _) => changes++;

        customer.SetSelection(7, "Old name");
        AreEqual((7, "Old name", 1), (customer.SelectedKey, customer.Text, changes), "SetSelection");
        customer.Focus();
        WindowDriver.Press(Keys.Enter);
        IsTrue(next.ContainsFocus && Equals(customer.SelectedKey, 7), "Enter keeps a selected row and moves on");

        customer.Focus();
        customer.SelectAll();
        TypeKeys(Keys.P, Keys.O, Keys.K);
        AreEqual((null, 2), (customer.SelectedKey, changes), "typing drops the old key at once");
        WindowDriver.Press(Keys.Enter);
        AreEqual((3, "Pokhara Traders", true), (customer.SelectedKey, customer.Text, next.ContainsFocus), "Enter picks the only match");
        IsTrue(customer.SelectedItem is Customer { Id: 3 }, "the row itself");

        customer.Text = "everest";
        customer.Focus();
        WindowDriver.Press(Keys.Enter);
        AreEqual(1, customer.SelectedKey, "an exact text wins over longer ones");

        customer.Text = "Nobody";
        customer.Focus();
        next.Focus();
        IsTrue(customer.ActiveError.Length > 0 && !customer.ValidateInput(), "a text that was not picked is an error");
        customer.AllowFreeText = true;
        IsTrue(customer.ValidateInput(), "unless free text is allowed");
        customer.AllowFreeText = false;
        customer.ClearSelection();
        IsTrue(customer.ValidateInput() && customer.Text == "", "empty is valid");
        customer.IsRequired = true;
        IsTrue(!customer.ValidateInput(), "unless it is required");
        customer.SetSelection(1, "Everest");
        IsTrue(customer.ActiveError == "", "a selection clears the error");

        customer.ReadOnly = true;
        IsTrue(!customer.OpenLookup(), "read-only editors do not open");
    }

    private static void LookupWindow()
    {
        var customer = new SubhuLookupBox { Source = Customers() };
        var next = new SubhuTextBox();
        using var form = Show(customer, next);
        customer.Focus();
        WhileOpen(
            () => WindowDriver.Press(Keys.F1),
            dialog =>
            {
                var list = ListOf(dialog);
                AreEqual((4, 0, "Customers"), (list.Items.Count, list.SelectedIndex, dialog.Text), "all rows at first");
                WindowDriver.Press(Keys.Down);
                WindowDriver.Press(Keys.Down);
                WindowDriver.Press(Keys.Up);
                AreEqual(1, list.SelectedIndex, "arrow keys move while the search text has the focus");
                WindowDriver.Press(Keys.Enter);
            });
        AreEqual((2, "Everest Stores"), (customer.SelectedKey, customer.Text), "Enter in the window");
        IsTrue(customer.ContainsFocus, "the focus comes back");

        WhileOpen(
            () => WindowDriver.Press(Keys.F1),
            dialog =>
            {
                TypeKeys(Keys.P, Keys.O, Keys.K);
                WindowDriver.Press(Keys.Enter);
            });
        AreEqual(3, customer.SelectedKey, "Enter right after typing waits for the new rows");

        WhileOpen(() => WindowDriver.Press(Keys.F1), _ => WindowDriver.Press(Keys.Escape));
        AreEqual((3, "Pokhara Traders"), (customer.SelectedKey, customer.Text), "Escape changes nothing");

        customer.Text = "e";
        WhileOpen(
            () => WindowDriver.Press(Keys.Enter),
            dialog =>
            {
                AreEqual(4, ListOf(dialog).Items.Count, "the typed text is the first search");
                WindowDriver.Press(Keys.Enter);
            });
        IsTrue(Equals(customer.SelectedKey, 1) && next.ContainsFocus, "Enter on several matches opens the window, then moves on");
    }

    private static void LookupErrors()
    {
        var search = new TaskCompletionSource<IReadOnlyList<Customer>>();
        var customer = new SubhuLookupBox
        {
            Source = new SubhuLookupSource<Customer>((_, _, _) => search.Task, row => row.Id, row => row.Name),
        };
        var failures = 0;
        customer.SearchFailed += (_, _) => failures++;
        var next = new SubhuTextBox();
        using (var form = Show(customer, next))
        {
            customer.Text = "a";
            customer.Focus();
            WindowDriver.Press(Keys.Enter);
            TypeKeys(Keys.End, Keys.B);
            search.SetResult([new Customer(9, "Late", 0)]);
            Application.DoEvents();
            AreEqual((null, "ab"), (customer.SelectedKey, customer.Text), "a late answer does not replace newer typing");

            search = new();
            WindowDriver.Press(Keys.Enter);
            search.SetException(new InvalidOperationException("No connection"));
            Application.DoEvents();
            IsTrue(failures == 1 && customer.ActiveError.Length > 0 && customer.ContainsFocus, "a failed search shows an error");

            WhileOpen(
                () => WindowDriver.Press(Keys.F1),
                dialog =>
                {
                    AreEqual((0, 2), (ListOf(dialog).Items.Count, failures), "a failed search in the window");
                    WindowDriver.Press(Keys.Enter);
                    IsTrue(dialog.Visible, "Enter without rows does nothing");
                    WindowDriver.Press(Keys.Escape);
                });

            search = new();
            WindowDriver.Press(Keys.Enter);
        }

        search.SetException(new InvalidOperationException("No connection"));
        Application.DoEvents();
        AreEqual(2, failures, "nothing happens after the form was closed");
    }

    private static void FormValidation()
    {
        var name = new SubhuTextBox { IsRequired = true, TabIndex = 0 };
        var hidden = new SubhuTextBox { IsRequired = true, Visible = false, TabIndex = 1 };
        var disabled = new SubhuTextBox { IsRequired = true, Enabled = false, TabIndex = 2 };
        var readOnly = new SubhuTextBox { IsRequired = true, ReadOnly = true, TabIndex = 3 };
        var amount = new SubhuNumericBox { IsRequired = true, Value = 0 };
        var unit = new SubhuComboBox { IsRequired = true, Top = 60 };
        unit.SetItems([1, 2], id => $"Unit {id}", id => id);
        var tabs = new SubhuTabControl { Top = 100, Size = new Size(380, 300), TabIndex = 4 };
        tabs.TabPages.Add(new TabPage("First"));
        tabs.TabPages.Add(new TabPage("Second") { Controls = { amount, unit } });
        using var form = new SubhuForm { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 0), Size = new Size(420, 500), ShowInTaskbar = false };
        form.Controls.AddRange([name, hidden, disabled, readOnly, tabs]);
        form.Show();
        Application.DoEvents();

        IsTrue(name.ActiveError == "", "no error while the user has not saved");
        IsTrue(!form.ValidateInput() && name.ContainsFocus && name.ActiveError.Length > 0, "the first error gets the focus");
        IsTrue(hidden.ActiveError == "" && disabled.ActiveError == "" && readOnly.ActiveError == "", "editors out of reach do not count");
        name.Text = "Ram";
        IsTrue(name.ActiveError == "", "the error goes away when the user types");
        IsTrue(!form.ValidateInput() && tabs.SelectedIndex == 1 && unit.ContainsFocus, "an error on another tab page opens it");
        AreEqual("", amount.ActiveError, "zero is a value");
        unit.SelectedValue = 2;
        IsTrue(form.ValidateInput(), "all is filled in");

        amount.Focus();
        TypeKeys(Keys.X);
        IsTrue(!form.ValidateInput() && amount.ContainsFocus, "typed text is checked before the editor is left");
        amount.Value = 5;
        form.ValidatingInput += (_, _) => name.ErrorText = name.Text == "Ram" ? "The name is in use." : "";
        IsTrue(!form.ValidateInput() && name.ActiveError == "The name is in use.", "a rule of the application");
        name.Text = "Sita";
        IsTrue(form.ValidateInput(), "the rule is checked again");
    }

    private static void FormColors()
    {
        var plain = new Label { Text = "Label" };
        var page = new TabPage("Page");
        var tabs = new SubhuTabControl { TabPages = { page } };
        var menu = new SubhuMenuStrip();
        using var form = new SubhuForm { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 0), ShowInTaskbar = false };
        form.Controls.AddRange([plain, tabs, menu]);
        form.Show();
        IsTrue(form.BackColor.GetBrightness() > 0.8 && menu.Font.Equals(Control.DefaultFont), "light");
        SubhuUI.Initialize(options => options.Palette = SubhuPalette.Dark);
        IsTrue(form.BackColor.GetBrightness() < 0.3 && plain.BackColor == form.BackColor && plain.ForeColor.GetBrightness() > 0.7, "dark form");
        IsTrue(page.BackColor.GetBrightness() < 0.3 && page.ForeColor.GetBrightness() > 0.7, "dark page");
        IsTrue(ToolStripManager.Renderer is SubhuToolStripRenderer, "standard menus");
        using var added = new TabPage("Later");
        tabs.TabPages.Add(added);
        IsTrue(added.BackColor == page.BackColor, "a page that is added later");
        Reset();
        IsTrue(form.BackColor.GetBrightness() > 0.8 && page.BackColor.GetBrightness() > 0.8, "light again");
    }

    private static void Tabs()
    {
        var inside = new SubhuTextBox();
        var tabs = new SubhuTabControl { Size = new Size(380, 200) };
        tabs.TabPages.Add(new TabPage("General") { Controls = { inside } });
        tabs.TabPages.Add(new TabPage("A page with a long title"));
        using var form = Show(tabs, new SubhuTextBox());
        for (var index = 0; index < 2; index++)
        {
            var needed = TextRenderer.MeasureText(tabs.TabPages[index].Text, tabs.Font).Width;
            IsTrue(tabs.GetTabRect(index).Width >= needed, $"tab {index} fits its text");
        }

        inside.Focus();
        WindowDriver.Press(Keys.Control | Keys.Tab);
        AreEqual(1, tabs.SelectedIndex, "Ctrl+Tab");
        tabs.Focus();
        WindowDriver.Press(Keys.Left);
        AreEqual(0, tabs.SelectedIndex, "arrow key");
        WindowDriver.Press(Keys.Enter);
        IsTrue(inside.ContainsFocus, "Enter goes into the page");
        var second = tabs.GetTabRect(1);
        WindowDriver.Click(tabs, new Point(second.X + second.Width / 2, second.Y + second.Height / 2));
        AreEqual(1, tabs.SelectedIndex, "mouse");
    }

    /// <summary>Opens a modal window, waits until its first search is done, and runs the check in it.</summary>
    private static void WhileOpen(Action open, Action<Form> check)
    {
        Exception? error = null;
        Form? dialog = null;
        var clock = Stopwatch.StartNew();
        using var timer = new System.Windows.Forms.Timer { Interval = 100 };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            try
            {
                if (dialog is null)
                {
                    dialog = Application.OpenForms.Cast<Form>().First(form => form.Modal);
                    check(dialog);
                }
                else
                {
                    // The window closes only after this event. A search can still be running, but never hang.
                    IsTrue(clock.ElapsedMilliseconds < 3000, "the window did not close");
                }

                timer.Start();
            }
            catch (Exception exception)
            {
                error = exception;
                dialog?.Close();
            }
        };
        timer.Start();
        open();
        timer.Stop();
        IsTrue(dialog is not null && error is null, error?.Message ?? "no window opened");
    }

    private static ListBox ListOf(Form dialog) => Descendants(dialog).OfType<ListBox>().Single();

    private static IEnumerable<Control> Descendants(Control parent) =>
        parent.Controls.Cast<Control>().SelectMany(child => Descendants(child).Prepend(child));

    private static SubhuLookupSource<Customer> Customers()
    {
        Customer[] rows = [new(1, "Everest", 120.5m), new(2, "Everest Stores", 0), new(3, "Pokhara Traders", 99), new(4, "Lumbini Steel", 1)];
        return new SubhuLookupSource<Customer>(rows, row => row.Id, row => row.Name) { Title = "Customers" }
            .AddColumn("Name", 200, row => row.Name)
            .AddColumn("Balance", 100, row => row.Balance, "N2", HorizontalAlignment.Right);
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

        var alive = references.Count(reference => reference.IsAlive);
        IsTrue(alive <= 1, $"{alive} of {references.Count} forms are still in memory");
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static List<WeakReference> CreateAndClose()
    {
        List<WeakReference> references = [];
        for (var i = 0; i < 5; i++)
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
        void Save(Form form, string name)
        {
            using var picture = new Bitmap(form.Width, form.Height);
            WindowDriver.Capture(form, picture);
            picture.Save(Path.Combine(folder, name + ".png"), ImageFormat.Png);
        }

        void SaveLookup(Form form, string name) => WhileOpen(
            () => Descendants(form).OfType<SubhuLookupBox>().Single().OpenLookup(),
            dialog =>
            {
                Save(dialog, name + "-Lookup");
                WindowDriver.Press(Keys.Escape);
            });

        foreach (var palette in new[] { SubhuPalette.Light, SubhuPalette.Dark })
        {
            foreach (var density in Enum.GetValues<SubhuDensity>())
            {
                SubhuUI.Initialize(options => (options.Palette, options.Density) = (palette, density));
                using var form = new GalleryForm { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 0), ShowInTaskbar = false };
                form.Show();
                Application.DoEvents();
                var name = $"{(palette.IsDark ? "Dark" : "Light")}-{density}";
                Save(form, name);
                if (density == SubhuDensity.Compact)
                {
                    var tabs = Descendants(form).OfType<SubhuTabControl>().Single();
                    tabs.SelectedIndex = 1;
                    SubhuValidation.Validate(tabs.SelectedTab!);
                    Save(form, name + "-Entry");
                    SaveLookup(form, name);
                    tabs.SelectedIndex = 2;
                    SubhuValidation.Validate(tabs.SelectedTab!);
                    Save(form, name + "-Grid");
                    foreach (var item in form.MainMenuStrip!.Items.Cast<ToolStripMenuItem>())
                    {
                        // Painted without opening it on the screen.
                        var menu = item.DropDown;
                        menu.PerformLayout();
                        using var picture = new Bitmap(menu.Width, menu.Height);
                        menu.DrawToBitmap(picture, new Rectangle(Point.Empty, menu.Size));
                        picture.Save(Path.Combine(folder, $"{name}-Menu-{item.Text!.Trim('&')}.png"), ImageFormat.Png);
                    }

                    form.RightToLeft = RightToLeft.Yes;
                    Save(form, name + "-RightToLeft-Grid");
                    tabs.SelectedIndex = 1;
                    Save(form, name + "-RightToLeft");
                    SaveLookup(form, name + "-RightToLeft");
                }
            }
        }
    }

    private static void Reset() => SubhuUI.Initialize(options =>
        (options.Palette, options.Density, options.EnableFocusAppearance, options.EnableKeyboardNavigation) =
            (SubhuPalette.Light, SubhuDensity.Compact, true, true));

    /// <summary>Shows the controls below each other in a form outside the screen.</summary>
    private static Form Show(params Control[] controls)
    {
        // Each process that runs at the same time has its own place. Windows ignores a click on a window that another one covers.
        var place = (Environment.Version.Major - 9) * 2 + (Environment.GetCommandLineArgs().Contains(Grid) ? 1 : 0);
        var form = new Form { StartPosition = FormStartPosition.Manual, Location = new Point(-5000 - 1500 * place, 0), Size = new Size(400, 600), ShowInTaskbar = false };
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
        var clock = Stopwatch.StartNew();
        try
        {
            check();
            Console.WriteLine($"ok    {name} ({clock.ElapsedMilliseconds} ms)");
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

    /// <summary>The native text box in an editor.</summary>
    private static TextBoxBase InnerOf(Control editor) => editor.Controls.OfType<TextBoxBase>().Single();

    private static void TypeKeys(params Keys[] keys)
    {
        foreach (var key in keys)
        {
            WindowDriver.Press(key);
        }
    }

    private sealed record Unit(int Id, string Name);

    private sealed record Customer(int Id, string Name, decimal Balance);

    private sealed class Row
    {
        public int? UnitId { get; set; }
    }
}
