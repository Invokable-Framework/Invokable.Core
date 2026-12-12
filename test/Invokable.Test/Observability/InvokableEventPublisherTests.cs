using Invokable.Observability;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Invokable.Observability;

public class InvokableEventPublisherTests
{
    [Test]
    public async Task PublishAsync_dispatches_custom_events_to_typed_handlers()
    {
        var handler = new Mock<IInvokableEventHandler<CustomEvent>>();
        var serviceProvider = new Mock<IServiceProvider>();
        serviceProvider
            .Setup(item => item.GetService(typeof(IEnumerable<IInvokableEventHandler<CustomEvent>>)))
            .Returns(new[] { handler.Object });
        var publisher = new InvokableEventPublisher(
            serviceProvider.Object,
            NullLogger<InvokableEventPublisher>.Instance);
        var customEvent = new CustomEvent("extension-event");

        await publisher.PublishAsync(customEvent);

        handler.Verify(item => item.HandleAsync(customEvent, It.IsAny<CancellationToken>()), Times.Once);
    }

    public sealed record CustomEvent(string Value) : IInvokableEvent;
}
