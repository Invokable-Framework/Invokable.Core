using Invokable.Observability;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Invokable;

public sealed class InvokableEventPublisher : IInvokableEventPublisher, IInvokableEventCatalog
{
    private readonly IServiceProvider serviceProvider;
    private readonly ILogger<InvokableEventPublisher> logger;

    public InvokableEventPublisher(IServiceProvider serviceProvider, ILogger<InvokableEventPublisher> logger, IEnumerable<InvokableEventHandlerDescriptor>? eventHandlers = null)
    {
        this.serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        EventHandlers = (eventHandlers ?? Enumerable.Empty<InvokableEventHandlerDescriptor>()).ToArray();
    }

    public IReadOnlyCollection<InvokableEventHandlerDescriptor> EventHandlers { get; }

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
