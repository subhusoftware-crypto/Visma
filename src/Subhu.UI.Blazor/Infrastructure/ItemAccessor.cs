namespace Subhu.UI.Blazor.Infrastructure;

/// <summary>Reads the text and value of items in lists.</summary>
internal static class ItemAccessor
{
    public static string Text<TItem>(TItem item, Func<TItem, string>? selector) =>
        selector is null ? item?.ToString() ?? "" : selector(item);

    public static TValue Value<TItem, TValue>(TItem item, Func<TItem, TValue>? selector)
    {
        if (selector is not null)
        {
            return selector(item);
        }

        return item is TValue value
            ? value
            : throw new InvalidOperationException(
                $"Set ItemValue to tell how to get a '{typeof(TValue)}' from an item of type '{typeof(TItem)}'.");
    }
}
