using Invokable.Configuration;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service;

/// <summary>Creates jobs and starts their execution.</summary>
public interface IJobService
{
    /// <summary>Creates and registers a job from an existing description.</summary>
    /// <param name="jobDescription">The target method and configuration from which the job is created.</param>
    /// <returns>The created runtime job.</returns>
    IJob Add(JobDescription jobDescription);

    /// <summary>Creates and registers a job under the supplied identifier from a delegate.</summary>
    /// <param name="jobId">The stable identifier of the job; the display name follows it until it is customized.</param>
    /// <param name="targetDelegate">The delegate whose target object and method are used by the job.</param>
    /// <param name="configure">Optional configuration for the generated job description.</param>
    /// <returns>The created runtime job.</returns>
    IJob Add(string jobId, Delegate targetDelegate, Action<IJobDescriptionBuilder>? configure = null);

    /// <summary>Creates and registers a job under the supplied identifier from a method-selection expression.</summary>
    /// <param name="jobId">The stable identifier of the job; the display name follows it until it is customized.</param>
    /// <typeparam name="T">The target-object type referenced by the expression.</typeparam>
    /// <param name="targetDelegate">An expression identifying the target method without invoking it.</param>
    /// <param name="configure">Optional configuration for the generated job description.</param>
    /// <returns>The created runtime job.</returns>
    IJob Add<T>(string jobId, Expression<Func<T, Delegate>> targetDelegate, Action<IJobDescriptionBuilder>? configure = null);

    /// <summary>Reads a registered job by its identifier.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <returns>The registered job.</returns>
    /// <exception cref="JobNotFoundException">Thrown when no job with the identifier is registered.</exception>
    IJob Read(string jobId);

    /// <summary>Finds a registered job by its identifier.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <returns>The registered job, or <see langword="null"/> when no job with the identifier is registered.</returns>
    IJob? Find(string jobId);

    /// <summary>Reads all registered jobs.</summary>
    /// <returns>A snapshot of all registered jobs.</returns>
    IReadOnlyCollection<IJob> ReadAll();

    /// <summary>Removes a job from the registry.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <returns><see langword="true"/> when the job was registered and has been removed.</returns>
    /// <remarks>Removing a job does not dispose a cached singleton target object; the target-object cache retains ownership until it is disposed.</remarks>
    bool Remove(string jobId);
    /// <summary>Sets whether a job accepts executions; a disabled job skips every execution until it is enabled again.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <param name="enabled">Whether the job accepts executions.</param>
    /// <returns>The updated job, or <see langword="null"/> when the job is not registered or does not expose a mutable enabled state.</returns>
    /// <remarks>The change applies to the running application only; the job configuration of the host application defines the state after a restart.</remarks>
    IJob? SetEnabled(string jobId, bool enabled);
    /// <summary>Renames a job; the display name appears in logs, events, and the web interfaces.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <param name="name">The new display name of the job.</param>
    /// <returns>The updated job, or <see langword="null"/> when the job is not registered or does not expose a mutable state.</returns>
    /// <remarks>The change applies to the running application only; the job configuration of the host application defines the state after a restart.</remarks>
    IJob? Rename(string jobId, string name);

    /// <summary>Sets the maximum number of parallel executions of a job.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <param name="maxConcurrency">The maximum number of parallel executions, or <see langword="null"/> for unlimited executions.</param>
    /// <returns>The updated job, or <see langword="null"/> when the job is not registered or does not expose a mutable state.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the limit is below 1.</exception>
    /// <remarks>The change applies to the running application and is persisted with the operational definition state; the next execution admits against the new limit.</remarks>
    IJob? SetMaxConcurrency(string jobId, int? maxConcurrency);

    /// <summary>Sets the maximum number of waiting executions of a job.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <param name="maxQueueDepth">The maximum number of waiting executions, <c>0</c> for an unbounded queue, or <see langword="null"/> for no queue.</param>
    /// <returns>The updated job, or <see langword="null"/> when the job is not registered or does not expose a mutable state.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the depth is below 0.</exception>
    /// <remarks>The change applies to the running application and is persisted with the operational definition state; the next execution admits against the new depth.</remarks>
    IJob? SetMaxQueueDepth(string jobId, int? maxQueueDepth);

    /// <summary>Executes a job and blocks until its task result is available.</summary>
    /// <param name="job">The job to execute.</param>
    /// <param name="arguments">Optional argument values for target-method parameters, keyed by parameter name.</param>
    /// <returns>The completed or failed execution task.</returns>
    IJobTask Execute(IJob job, IReadOnlyDictionary<string, object?>? arguments = null);

    /// <summary>Signals execution of a job and returns immediately with the job task handle.</summary>
    /// <param name="job">The job to execute.</param>
    /// <param name="cancellationToken">A token that can cancel the execution.</param>
    /// <param name="arguments">Optional argument values for target-method parameters, keyed by parameter name.</param>
    /// <returns>A task completing with the job task handle. Execution continues in the background; the handle's <see cref="IJobTask.Task"/> completes when execution has finished.</returns>
    Task<IJobTask> ExecuteAsync(IJob job, CancellationToken cancellationToken = default, IReadOnlyDictionary<string, object?>? arguments = null);

    /// <summary>Reads the persisted job definitions the service no longer knows — the orphaned definitions of the store.</summary>
    /// <param name="cancellationToken">The token that cancels the read.</param>
    /// <returns>The orphaned definitions; an empty collection when no store is configured.</returns>
    Task<IReadOnlyList<JobDefinitionInfo>> ReadOrphanedDefinitionsAsync(CancellationToken cancellationToken = default);

    /// <summary>Removes one orphaned job definition — a persisted definition whose job the service does not know.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <param name="cancellationToken">The token that cancels the removal.</param>
    /// <returns>The removal outcome: removed, not found, or still registered.</returns>
    Task<JobDefinitionRemoval> RemoveOrphanedDefinitionAsync(string jobId, CancellationToken cancellationToken = default);
}