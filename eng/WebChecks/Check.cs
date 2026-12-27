namespace Subhu.UI.WebChecks;

/// <summary>Runs checks and counts the failures.</summary>
internal static class Check
{
    public static int Passed { get; private set; }

    public static int Failed { get; private set; }

    public static async Task RunAsync(string name, Func<Task> check)
    {
        try
        {
            await check();
            Passed++;
        }
        catch (Exception exception)
        {
            Failed++;
            Console.WriteLine($"FAILED {name}: {exception.Message}");
        }
    }

    public static Task Run(string name, Action check) => RunAsync(name, () =>
    {
        check();
        return Task.CompletedTask;
    });

    public static void Equal<T>(T expected, T actual, string what)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new InvalidOperationException($"{what} is '{actual}' instead of '{expected}'.");
        }
    }

    public static void That(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
