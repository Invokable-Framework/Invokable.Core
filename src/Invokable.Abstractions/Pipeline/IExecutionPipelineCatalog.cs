namespace Invokable.Pipeline;

/// <summary>Exposes ordered pipeline middleware for read-only diagnostics.</summary>
public interface IExecutionPipelineCatalog
{
    /// <summary>Gets middleware types in the order in which the pipeline invokes them.</summary>
    IReadOnlyCollection<Type> MiddlewareTypes { get; }
}
