namespace Invokable.Exceptions;

/// <summary>Indicates that an automatically created target object could not be constructed.</summary>
public sealed class TargetObjectCreationException : InvokableException
{
    /// <summary>Creates an exception for a failed target-object construction.</summary>
    /// <param name="targetType">The target type that the service provider attempted to create.</param>
    /// <param name="jobName">The job associated with the target type.</param>
    /// <param name="innerException">The original construction failure.</param>
    public TargetObjectCreationException(Type targetType, string jobName, Exception innerException)
        : base($"The target object of type '{targetType.FullName}' for job '{jobName}' could not be created from the service provider.", innerException)
    {
        TargetType = targetType;
        JobName = jobName;
    }

    /// <summary>Gets the target type that could not be created.</summary>
    public Type TargetType { get; }

    /// <summary>Gets the name of the affected job.</summary>
    public string JobName { get; }
}
