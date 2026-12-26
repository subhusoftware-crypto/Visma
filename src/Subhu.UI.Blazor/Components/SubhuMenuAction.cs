namespace Subhu.UI.Blazor;

/// <summary>An entry in the menu of a <see cref="SubhuSplitButton"/>.</summary>
/// <param name="Text">The caption.</param>
/// <param name="InvokeAsync">The work to do when the user picks the entry.</param>
/// <param name="Disabled">Whether the entry is unavailable.</param>
public sealed record SubhuMenuAction(string Text, Func<Task> InvokeAsync, bool Disabled = false);

/// <summary>An option of a <see cref="SubhuRadioGroup{TValue}"/>.</summary>
/// <typeparam name="TValue">The value type.</typeparam>
/// <param name="Value">The value that the option stands for.</param>
/// <param name="Text">The caption.</param>
/// <param name="Disabled">Whether the option is unavailable.</param>
public sealed record SubhuOption<TValue>(TValue Value, string Text, bool Disabled = false);
