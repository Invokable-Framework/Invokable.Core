namespace Invokable.Observability;

public interface IInvokableEventCatalog
{
    IReadOnlyCollection<InvokableEventHandlerDescriptor> EventHandlers { get; }
}
