namespace Invokable;

/// <summary>Marks a parameter that receives a feature configuration injected by Invokable itself; the parameter resolver and the target-object creation recognize this marker and never resolve it from dependency injection.</summary>
/// <remarks>
/// The scope follows the injection point: a target-method parameter receives the job-scoped feature of the
/// executing job, a constructor parameter receives the global feature attached to the configuration builder.
/// The value is read eagerly at injection time and kept in the handle.
/// </remarks>
/// <typeparam name="TFeature">The type identifying the feature.</typeparam>
public interface IFeature<TFeature> where TFeature : class
{
    /// <summary>Gets the feature value, or <see langword="default"/> when none is configured.</summary>
    TFeature? Feature { get; }
}
