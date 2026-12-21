using Microsoft.Extensions.Logging;

namespace Invokable.Configuration;

/// <summary>Configures a job description while it is being registered.</summary>
public interface IJobDescriptionBuilder
{
    /// <summary>Sets the stable identifier and display name of the job.</summary>
    IJobDescriptionBuilder Id(string Id);

    /// <summary>Uses a reusable singleton target object when one is created automatically.</summary>
    IJobDescriptionBuilder AsSingleton();

    /// <summary>Creates a target object for each execution scope.</summary>
    IJobDescriptionBuilder AsScoped();

    /// <summary>Defines the default value of a target-method parameter for executions without an explicit argument.</summary>
    /// <param name="name">The name of the target-method parameter.</param>
    /// <param name="value">The default value handed to the parameter.</param>
    /// <returns>The same builder instance.</returns>
    /// <exception cref="Exceptions.JobArgumentMismatchException">Thrown when the target method has no parameter with the supplied name.</exception>
    /// <remarks>Registering the same parameter again overwrites its previous default value.</remarks>
    IJobDescriptionBuilder Parameter(string name, object? value);

    /// <summary>Limits the number of executions of the job that run in parallel.</summary>
    /// <param name="concurrency">The maximum number of parallel executions; must be at least 1.</param>
    /// <returns>The same builder instance.</returns>
    IJobDescriptionBuilder TaskLimit(int concurrency);

    /// <summary>Queues executions that exceed the concurrency limit instead of rejecting them.</summary>
    /// <param name="maxQueue">The maximum number of waiting executions; <c>0</c> means unbounded.</param>
    /// <returns>The same builder instance.</returns>
    /// <remarks>Queueing requires a concurrency limit configured through <see cref="TaskLimit"/>; the combination is validated when the job is created.</remarks>
    IJobDescriptionBuilder Queueable(int maxQueue = 0);

    /// <summary>Limits the duration of an execution; asynchronous target methods receive a cancellation token that fires when the timeout elapses.</summary>
    /// <param name="timeout">The maximum duration of an execution; must be greater than zero.</param>
    /// <returns>The same builder instance.</returns>
    IJobDescriptionBuilder Timeout(TimeSpan timeout);
    /// <summary>Marks the job as enabled; executions are admitted. This is the default.</summary>
    /// <returns>The same builder instance.</returns>
    IJobDescriptionBuilder Enabled();

    /// <summary>Marks the job as disabled; every execution of the job is skipped until it is enabled again.</summary>
    /// <returns>The same builder instance.</returns>
    IJobDescriptionBuilder Disabled();
    /// <summary>Sets the display name of the job used in logs, events, and the web interfaces.</summary>
    /// <param name="name">The non-empty display name of the job.</param>
    /// <returns>The same builder instance.</returns>
    IJobDescriptionBuilder Name(string name);

    /// <summary>Stores a feature description in the job description; extension libraries use this to persist their configuration.</summary>
    /// <typeparam name="TFeature">The type identifying the feature.</typeparam>
    /// <param name="feature">The feature description handed to the matching <see cref="Invokable.Factory.IJobFeatureFactory"/>.</param>
    /// <returns>The same builder instance.</returns>
    IJobDescriptionBuilder AddFeature<TFeature>(TFeature feature);

    /// <summary>Reads a feature description attached to the job; extensions use it to merge their configuration across several builder calls.</summary>
    /// <typeparam name="TFeature">The type identifying the feature.</typeparam>
    /// <param name="feature">The attached feature description, or <see langword="null"/> when none is attached.</param>
    /// <returns>The same builder instance.</returns>
    IJobDescriptionBuilder GetFeature<TFeature>(out TFeature? feature) where TFeature : class;

    /// <summary>Configures the job to log only into the journal of the job task. This is the default.</summary>
    /// <returns>The same builder instance.</returns>
    IJobDescriptionBuilder NullLogger();

    /// <summary>Configures the job to log into the journal of the job task and to forward entries to the logging of the host application.</summary>
    /// <returns>The same builder instance.</returns>
    IJobDescriptionBuilder ApplicationLogger();

    /// <summary>Configures the job to log into the journal of the job task and to forward entries to the supplied logger.</summary>
    /// <param name="logger">The logger that receives the forwarded entries.</param>
    /// <returns>The same builder instance.</returns>
    IJobDescriptionBuilder UseLogger(ILogger logger);
}