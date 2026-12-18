using Invokable.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace Invokable.Factory
{
    /// <summary>Builds runtime jobs and materializes their configured features.</summary>
    public class JobFactory : IJobFactory
    {
        private readonly ILogger<JobFactory> logger;
        private readonly IEnumerable<IJobFeatureFactory> featureFactories;

        /// <summary>Creates a job factory.</summary>
        /// <param name="logger">The logger used for feature-creation diagnostics.</param>
        /// <param name="featureFactories">Factories used to materialize configured features.</param>
        public JobFactory(ILogger<JobFactory> logger, IEnumerable<IJobFeatureFactory> featureFactories)
        {
            this.logger = logger;
            this.featureFactories = featureFactories;
        }

        /// <inheritdoc />
        /// <param name="jobDescription">The description containing target and feature configuration.</param>
        /// <returns>A runtime job whose feature configuration was applied by the registered feature factories.</returns>
        /// <exception cref="Invokable.Exceptions.InvokableConfigurationException">Thrown when the description combines queueing with a missing concurrency limit.</exception>
        public IJob CreateJob(JobDescription jobDescription)
        {
            if (jobDescription.MaxQueueDepth.HasValue && !jobDescription.MaxConcurrency.HasValue)
            {
                throw new Invokable.Exceptions.InvokableConfigurationException(
                    $"The job '{jobDescription.Id}' is configured as queueable but has no task limit. Queueing requires a concurrency limit.");
            }

            var job = new Job(jobDescription.Id, jobDescription.TargetObject, jobDescription.TargetMethod, jobDescription.TargetObjectLifetime)
            {
                Name = jobDescription.Name,
                DefaultArguments = jobDescription.DefaultArguments,
                MaxConcurrency = jobDescription.MaxConcurrency,
                MaxQueueDepth = jobDescription.MaxQueueDepth,
                Timeout = jobDescription.Timeout,
                LoggerKind = jobDescription.LoggerKind,
                Logger = jobDescription.Logger,
                Enabled = jobDescription.Enabled
            };

            ApplyFeatures(jobDescription, job);

            return job;
        }

        private void ApplyFeatures(JobDescription jobDescription, IJob job)
        {
            foreach (var jobFeatureFactory in featureFactories)
            {
                if (!jobDescription.Features.ContainsKey(jobFeatureFactory.FeatureType))
                {
                    continue;
                }

                jobFeatureFactory.ApplyFeature(jobDescription, job);

                logger.LogDebug("Applied feature {FeatureType} to job {JobId}", jobFeatureFactory.FeatureType, jobDescription.Id);
            }
        }
    }
}
