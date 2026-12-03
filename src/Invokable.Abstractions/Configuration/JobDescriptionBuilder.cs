namespace Invokable.Configuration;

public class JobDescriptionBuilder : IJobDescriptionBuilder
{
    private JobDescription jobDescription;

    public JobDescriptionBuilder(JobDescription jobDescription)
    {
        this.jobDescription = jobDescription;
    }

    public IJobDescriptionBuilder Id(string Id)
    {
        jobDescription.Id = Id;
        return this;
    }
}
