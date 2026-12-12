using System;

namespace Invokable.Factory
{
    /// <summary>Creates a feature value from a job feature description.</summary>
    public interface IJobFeatureFactory
    {
        /// <summary>Creates a feature value.</summary>
        object CreateFeature(object? featureDescription);

        /// <summary>Gets the type of feature produced by this factory.</summary>
        Type FeatureType { get; }

        /// <summary>Prevents direct implementation outside the abstraction assembly.</summary>
        internal int ImplementationToken { get; }
    }

    /// <summary>Creates a strongly typed feature.</summary>
    public interface IJobFeatureFactory<IFeature> : IJobFeatureFactory
    {
    }

    /// <summary>Base class for strongly typed feature factories.</summary>
    public abstract class JobFeatureFactory<TFeature> : IJobFeatureFactory<TFeature>
    {
        /// <summary>Creates a feature from its optional description.</summary>
        public abstract object CreateFeature(object? featureDescription);

        /// <summary>Gets the feature type represented by this factory.</summary>
        public Type FeatureType => typeof(TFeature);

        int IJobFeatureFactory.ImplementationToken => 0;
    }
}
