namespace Invokable.Observability;

/// <summary>Exposes registered event handlers for read-only diagnostics.</summary>
public interface IInvokableEventCatalog
{
    /// <summary>Gets descriptors for every registered event-handler mapping.</summary>
    IReadOnlyCollection<InvokableEventHandlerDescriptor> EventHandlers { get; }
}
