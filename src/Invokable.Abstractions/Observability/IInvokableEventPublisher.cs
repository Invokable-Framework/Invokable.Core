using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Observability;

public interface IInvokableEventPublisher
{
    Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
        where TEvent : IInvokableEvent;
}
