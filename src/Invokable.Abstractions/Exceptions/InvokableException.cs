namespace Invokable.Exceptions;

/// <summary>Base class for errors raised by Invokable.Core.</summary>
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
