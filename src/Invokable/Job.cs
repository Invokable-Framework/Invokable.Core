using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Invokable.Configuration;

namespace Invokable
{
    /// <summary>Runtime representation of a configured job.</summary>
    public sealed record Job(string Id, object? TargetObject, MethodInfo TargetMethod, TargetObjectLifetime TargetObjectLifetime = TargetObjectLifetime.Scoped) : IJob
    {
        /// <summary>Gets the display name of the job.</summary>
        public string Name { get; internal set; } = Id;

        /// <summary>Gets the features created for this job.</summary>
        public IReadOnlyDictionary<object, object?> Features { get; internal set; } = new Dictionary<object, object?>();
    }
}
