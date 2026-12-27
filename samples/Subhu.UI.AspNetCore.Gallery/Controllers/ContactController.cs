using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace Subhu.UI.AspNetCore.Gallery.Controllers;

public enum Topic
{
    Sales,

    [Display(Name = "Technical help")]
    Support,
}

public sealed class ContactForm
{
    [Required(ErrorMessage = "Enter a name.")]
    public string? Name { get; set; }

    [DataType(DataType.Password)]
    public string? Pin { get; set; }

    public Topic Topic { get; set; } = Topic.Support;

    [Display(Name = "Offices")]
    public List<string> Offices { get; set; } = ["Pokhara", "Bergen"];
}

public class ContactController : Controller
{
    public IActionResult Index() => View(new ContactForm());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Index(ContactForm form)
    {
        ViewData["Received"] = ModelState.IsValid ? $"Received {form.Name}, {form.Topic}, {string.Join("+", form.Offices)}" : null;
        return View(form);
    }
}
