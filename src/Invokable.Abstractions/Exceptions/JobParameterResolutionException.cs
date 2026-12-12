using System.Reflection;

namespace Invokable.Exceptions;

public sealed class JobParameterResolutionException : InvokableException
{
    public JobParameterResolutionException(string parameterName, Type parameterType, MethodInfo targetMethod)
        : base($"The parameter '{parameterName}' of type '{parameterType.FullName}' for '{targetMethod.DeclaringType?.FullName}.{targetMethod.Name}' could not be resolved from the execution context or service provider.")
    {
        ParameterName = parameterName;
        ParameterType = parameterType;
        TargetMethod = targetMethod;
    }

    public string ParameterName { get; }

    public Type ParameterType { get; }

    public MethodInfo TargetMethod { get; }
}
