namespace Invokable.Configuration;

/// <summary>Controls how automatically created target objects are reused.</summary>
public enum TargetObjectLifetime
{
    /// <summary>Create an object for each execution.</summary>
    Scoped,
    /// <summary>Reuse one object for the lifetime of the job cache.</summary>
    Singleton
}