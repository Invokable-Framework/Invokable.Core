using System;

namespace Invokable.Pipeline;

/// <summary>Declares that middleware must execute after another middleware type.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public sealed class ExecutionMiddlewareAfterAttribute : Attribute
{
    /// <summary>Creates an ordering declaration.</summary>
    public ExecutionMiddlewareAfterAttribute(Type middlewareType)
    {
        ArgumentNullException.ThrowIfNull(middlewareType);

        MiddlewareType = middlewareType;
    }

    /// <summary>Gets the middleware type that must run first.</summary>
    public Type MiddlewareType { get; }
}