namespace Subhu.UI;

/// <summary>The meaning of a message, badge, dialog or toast.</summary>
public enum SubhuSeverity
{
    /// <summary>Neutral information.</summary>
    Info,

    /// <summary>Something finished as expected.</summary>
    Success,

    /// <summary>Something needs attention.</summary>
    Warning,

    /// <summary>Something failed or is invalid.</summary>
    Error,
}

/// <summary>The visual weight of a button.</summary>
public enum SubhuButtonKind
{
    /// <summary>A normal action.</summary>
    Secondary,

    /// <summary>The main action of a view. Use one per view.</summary>
    Primary,

    /// <summary>A low-emphasis action without an outline.</summary>
    Subtle,

    /// <summary>An action that deletes or cannot be undone.</summary>
    Danger,
}
