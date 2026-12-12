using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Observability;

/// <summary>Handles one typed Invokable event.</summary>
public interface IInvokableEventHandler<in TEvent>
    where TEvent : IInvokableEvent
{
    /// <summary>Processes an event asynchronously.</summary>
    /// <param name="event">The event instance to process.</param>
    /// <param name="cancellationToken">A token that can cancel handler work.</param>
    /// <returns>A task that completes when the event has been handled.</returns>
    Task HandleAsync(TEvent @event, CancellationToken cancellationToken = default);
}
