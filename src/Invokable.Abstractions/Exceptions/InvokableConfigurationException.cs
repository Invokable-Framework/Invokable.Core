namespace Invokable.Exceptions;

public sealed class InvokableConfigurationException : InvokableException
{
    public InvokableConfigurationException(string message)
        : base(message)
    {
    }

    public InvokableConfigurationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
