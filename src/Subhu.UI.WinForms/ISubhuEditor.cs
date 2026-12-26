namespace Subhu.UI.WinForms;

/// <summary>An editor that can show a validation error.</summary>
public interface ISubhuEditor
{
    /// <summary>Raised when <see cref="ActiveError"/> changes.</summary>
    event EventHandler? ActiveErrorChanged;

    /// <summary>The error set by the application. Set empty text to clear it.</summary>
    string ErrorText { get; set; }

    /// <summary>
    /// The error shown now: a problem with the typed text, or else <see cref="ErrorText"/>. Empty when valid.
    /// </summary>
    string ActiveError { get; }
}
