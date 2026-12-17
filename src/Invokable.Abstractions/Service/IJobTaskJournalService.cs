using System;

namespace Invokable.Service;

/// <summary>Coordinates the journal of job tasks; the service is the single owner of the journal and publishes every recorded entry as <see cref="Invokable.Observability.JobTaskJournalEvent"/>.</summary>
public interface IJobTaskJournalService
{
    /// <summary>Records an entry in the journal of the job task; the entry is published as a journal event and, when a persistence is registered, written to it asynchronously in recording order.</summary>
    /// <param name="jobTask">The job task whose journal receives the entry.</param>
    /// <param name="entry">The entry to record.</param>
    void Record(IJobTask jobTask, JobTaskJournalEntry entry);

    /// <summary>Reads the journal entries of one job task; live entries come from the cache, entries of evicted or pre-restart tasks from the store when one is registered.</summary>
    /// <param name="jobTaskId">The unique identifier of the job task whose journal is read.</param>
    /// <returns>The entries in recording order, or an empty collection when nothing was recorded.</returns>
    Task<IReadOnlyList<JobTaskJournalEntry>> ReadEntriesAsync(Guid jobTaskId);

    /// <summary>Removes the cached journal entries of a job task from memory, for example when the task is evicted from the job task cache.</summary>
    /// <param name="jobTaskId">The unique identifier of the job task whose journal is discarded.</param>
    void Discard(Guid jobTaskId);
}
