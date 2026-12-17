namespace Invokable.Configuration;

/// <summary>Configures the in-memory cache of job tasks.</summary>
public sealed class JobTaskCacheOptions
{
    /// <summary>Gets or sets the maximum number of job tasks held in memory across all jobs; <see langword="null"/> means unlimited (the default).</summary>
    /// <remarks>When the cache exceeds the limit, the oldest finished job tasks are evicted; running and waiting executions are never evicted. The journal buffer of an evicted task is discarded with it.</remarks>
    public int? MaxJobTaskCache { get; set; }
}
