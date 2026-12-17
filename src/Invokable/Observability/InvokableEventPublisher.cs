using Invokable.Observability;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Invokable;

/// <summary>Publishes typed events to dependency-injection registered handlers.</summary>
/// <remarks>Handler exceptions are logged and do not escape into the publishing execution.</remarks>
public sealed class InvokableEventPublisher : IInvokableEventPublisher, IInvokableEventCatalog
{
    private readonly IServiceProvider serviceProvider;
    private readonly ILogger<InvokableEventPublisher> logger;

    /// <summary>Creates an event publisher.</summary>
    /// <param name="serviceProvider">Resolves handlers for each published event type.</param>
    /// <param name="logger">Receives handler failure diagnostics.</param>
    /// <param name="eventHandlers">Optional descriptors exposed through the diagnostic catalog.</param>
    public InvokableEventPublisher(IServiceProvider serviceProvider, ILogger<InvokableEventPublisher> logger, IEnumerable<InvokableEventHandlerDescriptor>? eventHandlers = null)
    {
        this.serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        EventHandlers = (eventHandlers ?? Enumerable.Empty<InvokableEventHandlerDescriptor>()).ToArray();
    }

    /// <inheritdoc />
    public IReadOnlyCollection<InvokableEventHandlerDescriptor> EventHandlers { get; }

    /// <inheritdoc />
    /// <typeparam name="TEvent">The event type to publish.</typeparam>
    /// <param name="event">The event instance delivered to every registered handler.</param>
    /// <param name="cancellationToken">The token forwarded to handlers.</param>
    /// <returns>A task that completes after all handlers have been invoked.</returns>
    public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
        where TEvent : IInvokableEvent
    {
        ArgumentNullException.ThrowIfNull(@event);

        foreach (var handler in serviceProvider.GetServices<IInvokableEventHandler<TEvent>>())
        {
            try
            {
                await handler.HandleAsync(@event, cancellationToken);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Invokable event handler {Handler} failed for event {EventType}.", handler.GetType().Name, typeof(TEvent).Name);
            }
        }
    }
}
