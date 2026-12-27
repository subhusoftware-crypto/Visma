using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Subhu.UI.AspNetCore.Gallery;

/// <summary>The lists of the sample.</summary>
public static class SampleData
{
    public static readonly string[] Cities = ["Bergen", "Bharatpur", "Biratnagar", "Birgunj", "Kathmandu", "Lalitpur", "Pokhara"];

    public static readonly SelectListItem[] Units = [new("Piece", "1"), new("Box", "2"), new("Kilogram", "3")];

    public static readonly SelectListItem[] Payments = [new("Cash", "cash"), new("Credit", "credit"), new("Card", "card", false, true)];

    public static IEnumerable<SelectListItem> CityItems => Cities.Select(city => new SelectListItem(city, city));
}

/// <summary>The entry that the sample page edits.</summary>
public sealed record Entry
{
    [Required(ErrorMessage = "Enter a name.")]
    [StringLength(60, ErrorMessage = "Enter at most 60 characters.")]
    [Display(Prompt = "Company name")]
    public string? Name { get; set; }

    [StringLength(200)]
    [Display(Description = "At most 200 characters")]
    public string? Notes { get; set; }

    [RegularExpression(@"\(\d{3}\) \d{3}-\d{4}", ErrorMessage = "Enter a phone number with ten digits.")]
    public string? Phone { get; set; }

    [EmailAddress(ErrorMessage = "Enter an email address.")]
    public string? Email { get; set; }

    [Range(0, 10_000_000, ErrorMessage = "Enter an amount from 0 to 10,000,000.")]
    public decimal? Amount { get; set; } = 1234.5m;

    [Range(1, 100_000, ErrorMessage = "Enter a quantity from 1 to 100,000.")]
    public int Quantity { get; set; } = 1500;

    public DateOnly? Date { get; set; } = new(2026, 1, 15);

    public TimeOnly? Time { get; set; } = new(9, 30);

    [Display(Name = "Unit")]
    [Required(ErrorMessage = "Choose a unit.")]
    public int? UnitId { get; set; } = 2;

    public string? City { get; set; }

    [Display(Name = "Second city")]
    public string? OtherCity { get; set; }

    public string Branch { get; set; } = "Kathmandu";

    public bool Taxable { get; set; } = true;

    public bool Urgent { get; set; }

    public string Payment { get; set; } = "cash";
}
