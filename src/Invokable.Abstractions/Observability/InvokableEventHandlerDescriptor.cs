namespace Invokable.Observability;

/// <summary>Describes a registered event type and its handler type.</summary>
public sealed record InvokableEventHandlerDescriptor(Type EventType, Type HandlerType);
