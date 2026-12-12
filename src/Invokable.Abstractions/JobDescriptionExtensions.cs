using Invokable.Configuration;

public static class JobDescriptionExtensions
{
    public static JobDescription AddFeature<TFeature>(this JobDescription jobDescription, TFeature feature)
    {
        jobDescription.Features[typeof(TFeature)] = feature;
        return jobDescription;
    }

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