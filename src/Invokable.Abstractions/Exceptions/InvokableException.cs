using System;

namespace Invokable.Exceptions;

/// <summary>Base class for errors raised by Invokable.Core.</summary>
public abstract class InvokableException : Exception
{
    /// <summary>Creates the exception with a message.</summary>
    /// <param name="message">The message describing the error.</param>
    protected InvokableException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with a message and an inner exception.</summary>
    /// <param name="message">The message describing the error.</param>
    /// <param name="innerException">The exception that caused this error.</param>
    protected InvokableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
