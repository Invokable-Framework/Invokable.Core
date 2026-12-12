namespace Invokable.Pipeline;

public interface IExecutionPipelineCatalog
{
    IReadOnlyCollection<Type> MiddlewareTypes { get; }
}
