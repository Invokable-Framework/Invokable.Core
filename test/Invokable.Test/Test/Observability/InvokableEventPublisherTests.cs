using Microsoft.Extensions.Logging.Abstractions;
using Moq;

using Invokable.Observability;
namespace Invokable.Test.Observability;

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

    [Test]
    public async Task PublishAsync_invokes_all_handlers_and_forwards_cancellation()
    {
        var firstHandler = new Mock<IInvokableEventHandler<CustomEvent>>();
        var secondHandler = new Mock<IInvokableEventHandler<CustomEvent>>();
        var serviceProvider = CreateServiceProvider(firstHandler.Object, secondHandler.Object);
        var publisher = new InvokableEventPublisher(serviceProvider.Object, NullLogger<InvokableEventPublisher>.Instance);
        using var cancellationSource = new CancellationTokenSource();
        var customEvent = new CustomEvent("extension-event");

        await publisher.PublishAsync(customEvent, cancellationSource.Token);

        firstHandler.Verify(item => item.HandleAsync(customEvent, cancellationSource.Token), Times.Once);
        secondHandler.Verify(item => item.HandleAsync(customEvent, cancellationSource.Token), Times.Once);
    }

    [Test]
    public async Task PublishAsync_does_not_propagate_handler_failures()
    {
        var failingHandler = new Mock<IInvokableEventHandler<CustomEvent>>();
        failingHandler
            .Setup(item => item.HandleAsync(It.IsAny<CustomEvent>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("handler failure"));
        var serviceProvider = CreateServiceProvider(failingHandler.Object);
        var publisher = new InvokableEventPublisher(serviceProvider.Object, NullLogger<InvokableEventPublisher>.Instance);

        await Assert.DoesNotThrowAsync(() => publisher.PublishAsync(new CustomEvent("extension-event")));
    }

    private static Mock<IServiceProvider> CreateServiceProvider(params IInvokableEventHandler<CustomEvent>[] handlers)
    {
        var serviceProvider = new Mock<IServiceProvider>();
        serviceProvider
            .Setup(item => item.GetService(typeof(IEnumerable<IInvokableEventHandler<CustomEvent>>)))
            .Returns(handlers);
        return serviceProvider;
    }

    public sealed record CustomEvent(string Value) : IInvokableEvent;
}
