namespace Invokable.Configuration;

public class JobDescriptionBuilder : IJobDescriptionBuilder
{
    private readonly JobDescription jobDescription;

    public JobDescriptionBuilder(JobDescription jobDescription)
    {
        this.jobDescription = jobDescription;
    }

    public IJobDescriptionBuilder Id(string Id)
    {
        jobDescription.Id = Id;
        return this;
    }

    public IJobDescriptionBuilder AsSingleton()
    {
        jobDescription.TargetObjectLifetime = TargetObjectLifetime.Singleton;
        return this;
    }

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
