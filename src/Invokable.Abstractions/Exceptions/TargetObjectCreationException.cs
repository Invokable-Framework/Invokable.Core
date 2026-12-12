namespace Invokable.Exceptions;

public sealed class TargetObjectCreationException : InvokableException
{
    public TargetObjectCreationException(Type targetType, string jobName, Exception innerException)
        : base($"The target object of type '{targetType.FullName}' for job '{jobName}' could not be created from the service provider.", innerException)
    {
        TargetType = targetType;
        JobName = jobName;
    }

    public Type TargetType { get; }

    public string JobName { get; }
}
