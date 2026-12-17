using Invokable.Storages;
using Invokable.Storages.Records;
using System.Collections.Generic;

namespace Invokable.Factory;

/// <summary>Maps between the live job task objects of an execution and the persistable records of a storage.</summary>
public sealed class JobTaskFactory
{
    /// <summary>Recreates a job task from a persisted record. No execution is attached; the completion task is already finished.</summary>
    /// <param name="job">The registered job the task belongs to.</param>
    /// <param name="record">The persisted snapshot of the job task.</param>
    /// <returns>The job task recreated from the store.</returns>
    public IJobTask CreatePersisted(IJob job, JobTaskRecord record)
    {
        var jobTask = new JobTask(job, record.SignalDate, record.JobTaskId)
        {
            StartDate = record.StartDate,
            EndDate = record.EndDate,
            Status = new JobTaskStatus(record.Status, record.StatusMessage),
            Result = record.Result,
            State = record.State,
            Arguments = record.Arguments ?? new Dictionary<string, object?>()
        };

        jobTask.CompletionSource.TrySetResult();
        return jobTask;
    }

    /// <summary>Creates the persistable snapshot of a live job task.</summary>
    /// <param name="jobTask">The live job task.</param>
    /// <returns>The record for a storage implementation.</returns>
    public JobTaskRecord CreateRecord(IJobTask jobTask)
    {
        return new JobTaskRecord(
            jobTask.JobTaskId,
            jobTask.Job.Id,
            jobTask.SignalDate,
            jobTask.StartDate,
            jobTask.EndDate,
            jobTask.Status.Status,
            jobTask.Status.Message,
            jobTask.State,
            jobTask.Result,
            jobTask.Arguments);
    }
}
