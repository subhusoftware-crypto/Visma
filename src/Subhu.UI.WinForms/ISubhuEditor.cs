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

    /// <summary>Whether <see cref="ValidateInput"/> reports an empty editor. Mark it with <see cref="SubhuLabel.IsRequired"/>.</summary>
    bool IsRequired { get; set; }

    /// <summary>Checks the typed text and <see cref="IsRequired"/> now. An empty editor is not reported before this call.</summary>
    /// <returns><see langword="true"/> when there is no <see cref="ActiveError"/>.</returns>
    bool ValidateInput();
}
