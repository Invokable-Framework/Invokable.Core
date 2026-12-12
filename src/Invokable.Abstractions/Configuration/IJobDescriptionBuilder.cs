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
}