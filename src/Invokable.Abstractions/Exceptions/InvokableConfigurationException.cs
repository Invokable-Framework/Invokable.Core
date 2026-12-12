namespace Invokable.Exceptions;

/// <summary>Indicates that Invokable configuration or module setup failed.</summary>
public sealed class InvokableConfigurationException : InvokableException
{
    /// <summary>Creates a configuration exception with a descriptive message.</summary>
    /// <param name="message">The explanation of the configuration failure.</param>
    public InvokableConfigurationException(string message)
        : base(message)
    {
    }

    /// <summary>Creates a configuration exception that preserves the original failure.</summary>
    /// <param name="message">The explanation of the configuration failure.</param>
    /// <param name="innerException">The original exception that caused the failure.</param>
    public InvokableConfigurationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
