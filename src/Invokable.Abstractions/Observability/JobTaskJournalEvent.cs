using System;

namespace Invokable.Observability;

/// <summary>Describes a journal entry written for one job task.</summary>
public sealed class JobTaskJournalEvent : IInvokableEvent
{
    /// <summary>Creates a journal event.</summary>
    public JobTaskJournalEvent(IJobTask jobTask, JobTaskJournalEntry entry)
    {
        JobTask = jobTask ?? throw new ArgumentNullException(nameof(jobTask));
        Entry = entry ?? throw new ArgumentNullException(nameof(entry));
    }

    /// <summary>Gets the job task whose journal received the entry.</summary>
    public IJobTask JobTask { get; }

    /// <summary>Gets the job of the job task.</summary>
    public IJob Job => JobTask.Job;

    /// <summary>Gets the journal entry that was recorded.</summary>
    public JobTaskJournalEntry Entry { get; }
}
