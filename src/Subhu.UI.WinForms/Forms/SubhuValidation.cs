using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>Checks all editors in a container at once, usually before a form is saved.</summary>
public static class SubhuValidation
{
    /// <summary>
    /// Checks every editor that the user can use, also on tab pages that are not open. Each wrong editor shows its error, and the
    /// first one in the tab order gets the focus. Hidden, disabled and read-only editors do not count as missing input.
    /// </summary>
    /// <param name="container">A form, panel or user control.</param>
    /// <returns><see langword="true"/> when no editor has an error.</returns>
    public static bool Validate(Control container)
    {
        ArgumentNullException.ThrowIfNull(container);

        Control? first = null;
        foreach (var (control, editor) in FindEditors(container))
        {
            if (!editor.ValidateInput())
            {
                first ??= control;
            }
        }

        if (first is null)
        {
            return true;
        }

        Show(first);
        return false;
    }

    private static IEnumerable<(Control Control, ISubhuEditor Editor)> FindEditors(Control container)
    {
        foreach (var child in container.Controls.Cast<Control>().OrderBy(control => control.TabIndex))
        {
            // Only the open tab page is visible, but the user can go to the others.
            if (!child.Enabled || !(child is TabPage || NativeMethods.HasVisibleStyle(child)))
            {
                continue;
            }

            if (child is ISubhuEditor editor)
            {
                yield return (child, editor);
                continue;
            }

            foreach (var found in FindEditors(child))
            {
                yield return found;
            }
        }
    }

    private static void Show(Control control)
    {
        // From the outside to the inside, because a page can be selected only when it is on an open page itself.
        var pages = new Stack<TabPage>();
        for (var parent = control.Parent; parent is not null; parent = parent.Parent)
        {
            if (parent is TabPage page)
            {
                pages.Push(page);
            }
        }

        foreach (var page in pages)
        {
            if (page.Parent is TabControl tabs)
            {
                tabs.SelectedTab = page;
            }
        }

        control.Focus();
    }
}
