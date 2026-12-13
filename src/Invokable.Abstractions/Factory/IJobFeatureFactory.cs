using Invokable;
using Invokable.Configuration;
using System;

namespace Invokable.Factory
{
    /// <summary>Transfers the feature configuration of a job description into the services of an extension when the job is created.</summary>
    public interface IJobFeatureFactory
    {
        /// <summary>Applies the feature configuration of the job description to the created job and the services of the extension.</summary>
        /// <param name="jobDescription">The job description whose feature is applied.</param>
        /// <param name="job">The job that was created from the description.</param>
        void ApplyFeature(JobDescription jobDescription, IJob job);

        /// <summary>Gets the type of feature handled by this factory.</summary>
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
        /// <summary>Applies the feature configuration of the job description to the created job and the services of the extension.</summary>
        /// <param name="jobDescription">The job description whose feature is applied.</param>
        /// <param name="job">The job that was created from the description.</param>
        public abstract void ApplyFeature(JobDescription jobDescription, IJob job);

        /// <summary>Gets the feature type represented by this factory.</summary>
        public Type FeatureType => typeof(TFeature);

        int IJobFeatureFactory.ImplementationToken => 0;
    }
}
