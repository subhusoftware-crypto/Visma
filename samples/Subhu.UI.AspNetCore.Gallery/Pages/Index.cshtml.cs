using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Subhu.UI.AspNetCore.Gallery.Pages;

public class IndexModel : PageModel
{
    [BindProperty]
    public Entry Input { get; set; } = new();

    [TempData]
    public string? Saved { get; set; }

    public IActionResult OnPost()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        Saved = Input.ToString();
        TempData.AddSubhuToast("The entry was saved.", SubhuSeverity.Success);
        return RedirectToPage();
    }

    public IActionResult OnPostDelete()
    {
        TempData.AddSubhuToast("The entry could not be deleted.", SubhuSeverity.Error);
        return RedirectToPage();
    }
}
