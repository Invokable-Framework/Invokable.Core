using System;

namespace Invokable.Factory
{
    public interface IJobFeatureFactory
    {
        object CreateFeature(object? featureDescription);

        Type FeatureType { get; }

        /// <summary>
        /// Sperrt die direkte Implementierung dieses Interfaces aus fremden Assemblys:
        /// Das Member ist abstrakt und internal, kann daher nur von Typen in dieser
        /// Assembly implementiert werden. Fremde Factories erben die Implementierung
        /// über <see cref="JobFeatureFactory{TFeature}"/>.
        /// </summary>
        internal int ImplementationToken { get; }
    }

    public interface IJobFeatureFactory<IFeature> : IJobFeatureFactory
    {
    }

    public abstract class JobFeatureFactory<TFeature> : IJobFeatureFactory<TFeature>
    {
        public abstract object CreateFeature(object? featureDescription);

        public Type FeatureType => typeof(TFeature);

        int IJobFeatureFactory.ImplementationToken => 0;
    }
}
