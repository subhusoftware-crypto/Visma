using System.Diagnostics.CodeAnalysis;

namespace Subhu.UI.Blazor;

// Razor markup files cannot carry a summary for the component class, so the summaries are here.

/// <summary>
/// Applies a palette and density to the components inside it. Without it, components use the light palette and the
/// comfortable density.
/// </summary>
public partial class SubhuThemeProvider;

/// <summary>A push button. Content is the caption.</summary>
public partial class SubhuButton;

/// <summary>A button with a main action and a menu of related actions.</summary>
public partial class SubhuSplitButton;

/// <summary>A caption for an editor.</summary>
public partial class SubhuLabel;

/// <summary>A message with a severity symbol.</summary>
public partial class SubhuValidationMessage;

/// <summary>A short status text or count.</summary>
public partial class SubhuBadge;

/// <summary>Shows the progress of a task, or that work is going on when the amount is unknown.</summary>
public partial class SubhuProgressBar;

/// <summary>
/// Shows a short text when the user points at or focuses the content. Do not put information that is needed only in a
/// tooltip. The content receives the ID for its <c>aria-describedby</c> attribute.
/// </summary>
public partial class SubhuToolTip;

/// <summary>A single-line text editor.</summary>
public partial class SubhuTextBox;

/// <summary>A text editor with several lines.</summary>
public partial class SubhuTextArea;

/// <summary>
/// A text editor with a fixed input pattern. <see cref="Mask"/> uses the mask language of
/// <see cref="System.ComponentModel.MaskedTextProvider"/>, as the Windows Forms editor does.
/// </summary>
public partial class SubhuMaskedTextBox;

/// <summary>A number editor with a range and up and down buttons. Use a nullable type to allow an empty value.</summary>
/// <typeparam name="TValue">A numeric type, or its nullable form.</typeparam>
public partial class SubhuNumericBox<TValue>;

/// <summary>A date editor that uses the browser's own calendar. Use a nullable type to allow an empty value.</summary>
/// <typeparam name="TValue"><see cref="DateOnly"/>, <see cref="DateTime"/> or <see cref="DateTimeOffset"/>, or a nullable form.</typeparam>
public partial class SubhuDatePicker<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] TValue>;

/// <summary>A time editor that uses the browser's own time input. Use a nullable type to allow an empty value.</summary>
/// <typeparam name="TValue"><see cref="TimeOnly"/> or <see cref="DateTime"/>, or a nullable form.</typeparam>
public partial class SubhuTimePicker<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] TValue>;

/// <summary>A check box.</summary>
public partial class SubhuCheckBox;

/// <summary>An on/off switch. Use it for settings that apply at once.</summary>
public partial class SubhuToggleSwitch;

/// <summary>A group of options from which the user picks one.</summary>
/// <typeparam name="TValue">The value type.</typeparam>
public partial class SubhuRadioGroup<TValue>;

/// <summary>A drop-down list that filters while the user types. The value is always one of the items.</summary>
/// <typeparam name="TItem">The item type.</typeparam>
/// <typeparam name="TValue">The value type.</typeparam>
public partial class SubhuComboBox<TItem, TValue>;

/// <summary>A text editor that suggests matching texts. The user can also enter other text.</summary>
public partial class SubhuAutoComplete;

/// <summary>A visible list from which the user picks one item.</summary>
/// <typeparam name="TItem">The item type.</typeparam>
/// <typeparam name="TValue">The value type.</typeparam>
public partial class SubhuListBox<TItem, TValue>;

/// <summary>A modal dialog. The rest of the page is unavailable while it is open.</summary>
public partial class SubhuDialog;

/// <summary>Shows the toasts of <see cref="SubhuToastService"/>. Add it once, in an interactive layout or page.</summary>
public partial class SubhuToastHost;
