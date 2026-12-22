using Invokable.Configuration;

namespace Invokable;

/// <summary>Provides typed access to the feature descriptions of a <see cref="JobDescription"/>.</summary>
public static class JobDescriptionExtensions
{
    /// <summary>Stores a feature description in the job description; extension libraries use this to persist their configuration.</summary>
    /// <typeparam name="TFeature">The type identifying the feature.</typeparam>
    /// <param name="jobDescription">The job description receiving the feature.</param>
    /// <param name="feature">The feature description handed to the matching <see cref="Invokable.Factory.IJobFeatureFactory"/>.</param>
    /// <returns>The same job description, allowing additional registrations to be chained.</returns>
    public static JobDescription AddFeature<TFeature>(this JobDescription jobDescription, TFeature feature)
    {
        jobDescription.Features[typeof(TFeature)] = feature;
        return jobDescription;
    }

    /// <summary>Reads a feature description from the job description.</summary>
    /// <typeparam name="TFeature">The type identifying the feature.</typeparam>
    /// <param name="jobDescription">The job description whose feature is read.</param>
    /// <param name="feature">The feature description, or <see langword="default"/> when none is stored.</param>
    public static void GetFeature<TFeature>(this JobDescription jobDescription, out TFeature? feature)
    {
        if (jobDescription.Features.TryGetValue(typeof(TFeature), out var value) && value is TFeature typedValue)
        {
            feature = typedValue;
        }
        else
        {
            feature = default;
        }

        return;
    }
}
