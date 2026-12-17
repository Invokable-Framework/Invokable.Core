using System;

namespace Invokable.Exceptions;

/// <summary>Indicates that a job-task lookup by identifier failed because no job task with the identifier is recorded.</summary>
public sealed class JobTaskNotFoundException : InvokableException
{
    /// <summary>Creates an exception for a job-task identifier that is not recorded.</summary>
    /// <param name="jobTaskId">The job-task identifier that could not be found.</param>
    public JobTaskNotFoundException(Guid jobTaskId)
        : base($"A job task with the ID '{jobTaskId}' is not recorded.")
    {
        JobTaskId = jobTaskId;
    }

    /// <summary>Gets the job-task identifier that could not be found.</summary>
    public Guid JobTaskId { get; }
}
