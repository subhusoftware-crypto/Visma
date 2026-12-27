namespace Subhu.UI.WinForms.Gallery;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        SubhuUI.Initialize();
        Application.Run(new GalleryForm());
    }
}
