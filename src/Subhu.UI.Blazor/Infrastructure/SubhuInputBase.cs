using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Subhu.UI.Blazor;

/// <summary>
/// The base of all Subhu editors. It adds a label, help text and error messages to the framework's
/// <see cref="InputBase{TValue}"/>, so editors work with <c>@bind-Value</c> and <see cref="EditForm"/>.
/// </summary>
/// <typeparam name="TValue">The value type.</typeparam>
public abstract class SubhuInputBase<TValue> : InputBase<TValue>
{
    private readonly string _generatedId = Infrastructure.ElementId.Next();

    /// <summary>The caption. Without it, pass <c>aria-label</c> or point a <see cref="SubhuLabel"/> to <see cref="Id"/>.</summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>A short explanation shown below the editor.</summary>
    [Parameter]
    public string? HelpText { get; set; }

    /// <summary>
    /// An error set by the application. Validation messages of a surrounding <see cref="EditForm"/> are shown as well.
    /// </summary>
    [Parameter]
    public string? ErrorText { get; set; }

    /// <summary>The <c>id</c> of the input element. A unique value is generated when it is not set.</summary>
    [Parameter]
    public string? Id { get; set; }

    /// <summary>Whether the editor is unavailable.</summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>Whether the user can read and copy, but not change, the value.</summary>
    [Parameter]
    public bool ReadOnly { get; set; }

    /// <summary>Whether the caption marks the field as required. This does not validate the value.</summary>
    [Parameter]
    public bool Required { get; set; }

    private protected SubhuInputBase()
    {
    }

    private protected string InputId => Id ?? _generatedId;

    /// <summary>An error in the typed text, kept here because a form may not be present to report it.</summary>
    private protected string? InputError { get; set; }

    private protected IReadOnlyList<string> Errors
    {
        get
        {
            var errors = new List<string>();
            if (!string.IsNullOrEmpty(ErrorText))
            {
                errors.Add(ErrorText);
            }

            // EditContext is null when the editor is used without a form.
            if (EditContext is { } context)
            {
                errors.AddRange(context.GetValidationMessages(FieldIdentifier));
            }
            else if (!string.IsNullOrEmpty(InputError))
            {
                errors.Add(InputError);
            }

            return errors;
        }
    }

    private protected bool IsInvalid => Errors.Count > 0;

    private protected string? AriaInvalid => IsInvalid ? "true" : null;

    private protected string? AriaRequired => Required ? "true" : null;

    private protected string? DescribedBy => IsInvalid || !string.IsNullOrEmpty(HelpText) ? DescriptionId : null;

    private protected string DescriptionId => InputId + "-description";

    private protected string InputClass(string name) => $"{name} {CssClass}".TrimEnd();
}
