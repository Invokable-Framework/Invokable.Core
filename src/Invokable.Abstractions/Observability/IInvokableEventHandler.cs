using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Observability;

public interface IInvokableEventHandler<in TEvent>
    where TEvent : IInvokableEvent
{
    Task HandleAsync(TEvent @event, CancellationToken cancellationToken = default);
}
