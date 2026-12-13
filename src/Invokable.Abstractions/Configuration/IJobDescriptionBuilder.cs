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
}