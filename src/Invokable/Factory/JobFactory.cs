using Invokable.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace Invokable.Factory
{
    public class JobFactory : IJobFactory
    {
        private readonly ILogger<JobFactory> logger;
        private readonly IEnumerable<IJobFeatureFactory> featureFactories;

        public JobFactory(ILogger<JobFactory> logger, IEnumerable<IJobFeatureFactory> featureFactories)
        {
            this.logger = logger;
            this.featureFactories = featureFactories;
        }

        public IJob CreateJob(JobDescription jobDescription)
        {
            var job = new Job(jobDescription.Id, jobDescription.TargetObject, jobDescription.TargetMethod, jobDescription.TargetObjectLifetime)
            {
                Name = jobDescription.Name,
                Features = BuildJobFeatures(jobDescription)
            };

            return job;
        }

        private ReadOnlyDictionary<object, object?> BuildJobFeatures(JobDescription jobDescription)
        {
            var features = new Dictionary<object, object?>();

            foreach (var jobFeatureFactory in featureFactories)
            {
                if (jobDescription.Features.TryGetValue(jobFeatureFactory.FeatureType, out var featureDescription))
                {
                    var feature = jobFeatureFactory.CreateFeature(featureDescription);

                    features[jobFeatureFactory.FeatureType] = feature;

                    logger.LogDebug("Created feature {FeatureType} for job {JobId}", jobFeatureFactory.FeatureType, jobDescription.Id);
                }
            }

            return new ReadOnlyDictionary<object, object?>(features);
        }
    }
}
