using System.Reflection;

namespace Invokable.Exceptions;

/// <summary>Indicates that an argument does not match a parameter of the target method.</summary>
public sealed class JobArgumentMismatchException : InvokableException
{
    /// <summary>Creates an exception for an argument that does not match the target method.</summary>
    /// <param name="argumentName">The name of the mismatching argument.</param>
    /// <param name="targetMethod">The method whose invocation requires the argument.</param>
    /// <param name="reason">The reason why the argument does not match.</param>
    public JobArgumentMismatchException(string argumentName, MethodInfo targetMethod, string reason)
        : base($"The argument '{argumentName}' for '{targetMethod.DeclaringType?.FullName}.{targetMethod.Name}' does not match: {reason}")
    {
        ArgumentName = argumentName;
        TargetMethod = targetMethod;
    }

    /// <summary>Gets the name of the mismatching argument.</summary>
    public string ArgumentName { get; }

    /// <summary>Gets the method whose invocation requires the argument.</summary>
    public MethodInfo TargetMethod { get; }
}
