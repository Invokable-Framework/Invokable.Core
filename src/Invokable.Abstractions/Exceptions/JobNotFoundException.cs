namespace Invokable.Exceptions;

/// <summary>Indicates that a job lookup by identifier failed because no job with the identifier is registered.</summary>
public sealed class JobNotFoundException : InvokableException
{
    /// <summary>Creates an exception for a job identifier that is not registered.</summary>
    /// <param name="jobId">The job identifier that could not be found.</param>
    public JobNotFoundException(string jobId)
        : base($"A job with the ID '{jobId}' is not registered.")
    {
        JobId = jobId;
    }

    /// <summary>Gets the job identifier that could not be found.</summary>
    public string JobId { get; }
}
