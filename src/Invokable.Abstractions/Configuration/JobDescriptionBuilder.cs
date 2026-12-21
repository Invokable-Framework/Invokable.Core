using Microsoft.Extensions.Logging;

namespace Invokable.Configuration;

/// <summary>Mutates a <see cref="JobDescription"/> during fluent job configuration.</summary>
public class JobDescriptionBuilder : IJobDescriptionBuilder
{
    private readonly JobDescription jobDescription;

    /// <summary>Creates a builder for the supplied job description.</summary>
    /// <param name="jobDescription">The description that will be modified.</param>
    public JobDescriptionBuilder(JobDescription jobDescription)
    {
        this.jobDescription = jobDescription;
    }

    /// <inheritdoc />
    /// <param name="Id">The non-empty identifier assigned to the description.</param>
    /// <returns>This builder instance.</returns>
    public IJobDescriptionBuilder Id(string Id)
    {
        var previousId = jobDescription.Id;
        jobDescription.Id = Id;

        // The display name follows the identifier while it was not explicitly customized.
        if (jobDescription.Name == previousId)
        {
            jobDescription.Name = Id;
        }

        return this;
    }

    /// <inheritdoc />
    /// <returns>This builder instance.</returns>
    public IJobDescriptionBuilder AsSingleton()
    {
        jobDescription.TargetObjectLifetime = TargetObjectLifetime.Singleton;
        return this;
    }

    /// <inheritdoc />
    /// <returns>This builder instance.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the description already owns an explicit target object.</exception>
    public IJobDescriptionBuilder AsScoped()
    {
        if (jobDescription.TargetObject is not null)
        {
            throw new InvalidOperationException("A job with an explicitly provided TargetObject cannot use scoped lifetime.");
        }

        jobDescription.TargetObjectLifetime = TargetObjectLifetime.Scoped;
        return this;
    }

    /// <inheritdoc />
    /// <returns>This builder instance.</returns>
    /// <exception cref="Invokable.Exceptions.JobArgumentMismatchException">Thrown when the target method has no parameter with the supplied name.</exception>
    public IJobDescriptionBuilder Parameter(string name, object? value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var parameters = jobDescription.TargetMethod.GetParameters();
        if (!parameters.Any(parameter => parameter.Name == name))
        {
            throw new Invokable.Exceptions.JobArgumentMismatchException(
                name,
                jobDescription.TargetMethod,
                "the target method has no parameter with this name.");
        }

        jobDescription.DefaultArguments[name] = value;
        return this;
    }

    /// <inheritdoc />
    /// <returns>This builder instance.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the concurrency is less than 1.</exception>
    public IJobDescriptionBuilder TaskLimit(int concurrency)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(concurrency, 1);

        jobDescription.MaxConcurrency = concurrency;
        return this;
    }

    /// <inheritdoc />
    /// <returns>This builder instance.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the maximum queue depth is negative.</exception>
    public IJobDescriptionBuilder Queueable(int maxQueue = 0)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxQueue, 0);

        jobDescription.MaxQueueDepth = maxQueue;
        return this;
    }

    /// <inheritdoc />
    /// <returns>This builder instance.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the timeout is zero or negative.</exception>
    /// <exception cref="Invokable.Exceptions.InvokableConfigurationException">Thrown when the target method does not accept a cancellation token.</exception>
    public IJobDescriptionBuilder Timeout(TimeSpan timeout)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(timeout, TimeSpan.Zero);

        var parameters = jobDescription.TargetMethod.GetParameters();
        if (!parameters.Any(parameter => parameter.ParameterType == typeof(CancellationToken)))
        {
            throw new Invokable.Exceptions.InvokableConfigurationException(
                $"The job '{jobDescription.Id}' has a timeout configured, but its target method '{jobDescription.TargetMethod.DeclaringType?.FullName}.{jobDescription.TargetMethod.Name}' does not accept a CancellationToken. Methods must accept and honour the cancellation token so the execution can abort cooperatively.");
        }

        jobDescription.Timeout = timeout;
        return this;
    }
    /// <inheritdoc />
    /// <returns>This builder instance.</returns>
    public IJobDescriptionBuilder Enabled()
    {
        jobDescription.Enabled = true;
        return this;
    }

    /// <inheritdoc />
    /// <returns>This builder instance.</returns>
    public IJobDescriptionBuilder Disabled()
    {
        jobDescription.Enabled = false;
        return this;
    }

    /// <inheritdoc />
    /// <returns>This builder instance.</returns>
    public IJobDescriptionBuilder Name(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        jobDescription.Name = name;
        return this;
    }

    /// <inheritdoc />
    /// <returns>This builder instance.</returns>
    public IJobDescriptionBuilder AddFeature<TFeature>(TFeature feature)
    {
        jobDescription.AddFeature(feature);
        return this;
    }

    /// <inheritdoc />
    public IJobDescriptionBuilder GetFeature<TFeature>(out TFeature? feature) where TFeature : class
    {
        jobDescription.GetFeature(out feature);
        return this;
    }

    /// <inheritdoc />
    /// <returns>This builder instance.</returns>
    public IJobDescriptionBuilder NullLogger()
    {
        jobDescription.LoggerKind = JobLoggerKind.Null;
        jobDescription.Logger = null;
        return this;
    }

    /// <inheritdoc />
    /// <returns>This builder instance.</returns>
    public IJobDescriptionBuilder ApplicationLogger()
    {
        jobDescription.LoggerKind = JobLoggerKind.Application;
        jobDescription.Logger = null;
        return this;
    }

    /// <inheritdoc />
    /// <returns>This builder instance.</returns>
    /// <exception cref="ArgumentNullException">Thrown when the logger is null; use <see cref="NullLogger"/> instead.</exception>
    public IJobDescriptionBuilder UseLogger(ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);

        jobDescription.LoggerKind = JobLoggerKind.Custom;
        jobDescription.Logger = logger;
        return this;
    }
}
