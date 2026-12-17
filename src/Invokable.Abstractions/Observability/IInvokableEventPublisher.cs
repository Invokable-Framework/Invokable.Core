using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Observability;

/// <summary>Publishes typed events to their registered handlers.</summary>
public interface IInvokableEventPublisher
{
    /// <summary>Publishes an event and forwards cancellation to its handlers.</summary>
    /// <typeparam name="TEvent">The event type to publish.</typeparam>
    /// <param name="event">The event instance delivered to registered handlers.</param>
    /// <param name="cancellationToken">A token forwarded to the handlers.</param>
    /// <returns>A task that completes after all registered handlers have been invoked.</returns>
    Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
        where TEvent : IInvokableEvent;
}
