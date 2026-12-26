using System.Globalization;

namespace Subhu.UI.Blazor.Infrastructure;

internal static class ElementId
{
    private static long _last;

    /// <summary>Returns an ID that is unique in the process, and so also on the page.</summary>
    public static string Next() => "vui-" + Interlocked.Increment(ref _last).ToString(CultureInfo.InvariantCulture);
}
