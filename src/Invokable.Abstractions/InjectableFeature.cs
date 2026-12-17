namespace Invokable;

/// <summary>The generic feature handle created and injected by Invokable; it captures the feature value eagerly at injection time.</summary>
/// <typeparam name="TFeature">The type identifying the feature.</typeparam>
public sealed class InjectableFeature<TFeature> : IFeature<TFeature> where TFeature : class
{
    /// <summary>Creates the feature handle.</summary>
    /// <param name="feature">The feature value, or <see langword="default"/> when none is configured.</param>
    public InjectableFeature(TFeature? feature)
    {
        Feature = feature;
    }

    /// <inheritdoc />
    public TFeature? Feature { get; }
}
