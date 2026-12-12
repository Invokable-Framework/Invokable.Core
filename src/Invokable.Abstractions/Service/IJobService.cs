using Invokable.Configuration;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service;

/// <summary>Creates jobs and starts their execution.</summary>
public interface IJobService
{
    /// <summary>Creates and registers a job from an existing description.</summary>
    /// <param name="jobDescription">The target method and configuration from which the job is created.</param>
    /// <returns>The created runtime job.</returns>
    IJob Add(JobDescription jobDescription);

    /// <summary>Creates and registers a job from a target-object delegate selector.</summary>
    /// <typeparam name="T">The target-object type used by the selector.</typeparam>
    /// <param name="targetDelegate">A selector identifying the target method.</param>
    /// <param name="configure">Optional configuration for the generated job description.</param>
    /// <returns>The created runtime job.</returns>
    IJob Add<T>(Func<T, Delegate> targetDelegate, Action<IJobDescriptionBuilder>? configure = null);

    /// <summary>Creates and registers a job from a delegate.</summary>
    /// <param name="targetDelegate">The delegate whose target object and method are used by the job.</param>
    /// <param name="configure">Optional configuration for the generated job description.</param>
    /// <returns>The created runtime job.</returns>
    IJob Add(Delegate targetDelegate, Action<IJobDescriptionBuilder>? configure = null);

    /// <summary>Creates and registers a job from a method-selection expression.</summary>
    /// <typeparam name="T">The target-object type referenced by the expression.</typeparam>
    /// <param name="targetDelegate">An expression identifying the target method without invoking it.</param>
    /// <param name="configure">Optional configuration for the generated job description.</param>
    /// <returns>The created runtime job.</returns>
    IJob Add<T>(Expression<Func<T, Delegate>> targetDelegate, Action<IJobDescriptionBuilder>? configure = null);

    /// <summary>Executes a job and blocks until its task result is available.</summary>
    /// <param name="job">The job to execute.</param>
    /// <returns>The completed or failed execution task.</returns>
    IJobTask Execute(IJob job);

    /// <summary>Executes a job asynchronously and returns when execution has finished.</summary>
    /// <param name="job">The job to execute.</param>
    /// <param name="cancellationToken">A token that can cancel the execution.</param>
    /// <returns>A task producing the completed, skipped, failed, or cancelled job task.</returns>
    Task<IJobTask> ExecuteAsync(IJob job, CancellationToken cancellationToken = default);
}