using System;

namespace Invokable.Pipeline;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public sealed class ExecutionMiddlewareAfterAttribute : Attribute
{
    public ExecutionMiddlewareAfterAttribute(Type middlewareType)
    {
        ArgumentNullException.ThrowIfNull(middlewareType);

        MiddlewareType = middlewareType;
    }

    public Type MiddlewareType { get; }
}