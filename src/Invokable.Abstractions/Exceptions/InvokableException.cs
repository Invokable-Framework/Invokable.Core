namespace Invokable.Exceptions;

public abstract class InvokableException : Exception
{
    protected InvokableException(string message)
        : base(message)
    {
    }

    protected InvokableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
