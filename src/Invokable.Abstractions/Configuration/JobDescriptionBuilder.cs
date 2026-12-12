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
        jobDescription.Id = Id;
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
}
