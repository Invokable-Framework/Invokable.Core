namespace Invokable.Configuration;

/// <summary>Configures the in-memory cache of job tasks.</summary>
public sealed class JobTaskCacheOptions
{
    /// <summary>Gets or sets the maximum number of job tasks held in memory across all jobs; <see langword="null"/> means unlimited (the default).</summary>
    /// <remarks>When the cache exceeds the limit, the oldest finished job tasks are evicted; running and waiting executions are never evicted. The journal buffer of an evicted task is discarded with it.</remarks>
    public int? MaxJobTaskCache { get; set; }

    /// <summary>Gets or sets the maximum age of a job task in the cache; <see langword="null"/> means no age-based removal (the default).</summary>
    /// <remarks>Finished job tasks older than this span are removed whenever new executions are recorded. To remove aged tasks without new executions, call <see cref="Invokable.Service.IJobTaskService.RemoveTasksOlderThan"/> periodically from the host application. Running and waiting executions are never removed.</remarks>
    public TimeSpan? RemoveTasksAfter { get; set; }
}
