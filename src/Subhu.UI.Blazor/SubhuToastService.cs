using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Subhu.UI.Blazor;

/// <summary>Registers the services of the package.</summary>
public static class SubhuUIServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="SubhuToastService"/>. Only toasts need it. In an app with a server and a client project, call it in
    /// both.
    /// </summary>
    /// <param name="services">The service collection.</param>
    public static IServiceCollection AddSubhuUI(this IServiceCollection services)
    {
        services.TryAddScoped<SubhuToastService>();
        return services;
    }
}

/// <summary>
/// Shows short messages that do not take focus or stop work. The messages appear in a <see cref="SubhuToastHost"/> with the
/// same interactive render mode. Use a <see cref="SubhuDialog"/> for something the user must act on.
/// </summary>
public sealed class SubhuToastService
{
    private static readonly TimeSpan DefaultDuration = TimeSpan.FromSeconds(6);

    internal event Action<ToastMessage>? Shown;

    /// <summary>Shows a toast.</summary>
    /// <param name="message">The message.</param>
    /// <param name="severity">The meaning of the message.</param>
    /// <param name="duration">
    /// How long the toast stays. By default errors stay until the user closes them and other messages stay for six seconds.
    /// Use <see cref="Timeout.InfiniteTimeSpan"/> to keep any toast open.
    /// </param>
    /// <exception cref="InvalidOperationException">No toast host is active, so nobody would see the message.</exception>
    public void Show(string message, SubhuSeverity severity = SubhuSeverity.Info, TimeSpan? duration = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        if (Shown is null)
        {
            throw new InvalidOperationException(
                $"Add a {nameof(SubhuToastHost)} with the same interactive render mode as the component that shows the toast.");
        }

        var stay = duration ?? (severity == SubhuSeverity.Error ? Timeout.InfiniteTimeSpan : DefaultDuration);
        Shown(new ToastMessage(message, severity, stay));
    }

    internal sealed record ToastMessage(string Text, SubhuSeverity Severity, TimeSpan Duration)
    {
        public string Id { get; } = Infrastructure.ElementId.Next();
    }
}
