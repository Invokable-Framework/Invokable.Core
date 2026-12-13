using Invokable.Exceptions;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;

namespace Invokable.Configuration;

/// <summary>Collects job descriptions during configuration. The registered descriptions are materialized into the job service at startup.</summary>
public class JobDescriptionCollection
{
    private readonly Dictionary<string, JobDescription> jobDescriptions = new Dictionary<string, JobDescription>();

    /// <summary>Registers an existing job description.</summary>
    /// <param name="jobDescription">The description containing the target method and job options.</param>
    /// <returns>The same collection, allowing additional registrations to be chained.</returns>
    /// <exception cref="InvalidOperationException">Thrown when a job with the identifier is already registered.</exception>
    public JobDescriptionCollection Add(JobDescription jobDescription)
    {
        ArgumentNullException.ThrowIfNull(jobDescription);

        if (jobDescriptions.ContainsKey(jobDescription.Id))
        {
            throw new InvalidOperationException($"A job with the ID '{jobDescription.Id}' is already registered.");
        }

        jobDescriptions.Add(jobDescription.Id, jobDescription);
        return this;
    }

    /// <summary>Registers a job from a delegate and uses the delegate target as the explicit target object.</summary>
    /// <param name="targetDelegate">The delegate whose method will be invoked.</param>
    /// <param name="configure">Optional configuration for the generated job description.</param>
    /// <returns>The same collection, allowing additional registrations to be chained.</returns>
    public JobDescriptionCollection Add(Delegate targetDelegate, Action<IJobDescriptionBuilder>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(targetDelegate);

        return Add(CreateDescription(targetDelegate.Target, targetDelegate.Method, configure));
    }

    /// <summary>Registers a job whose target method is selected through an expression.</summary>
    /// <typeparam name="T">The target-object type referenced by the expression.</typeparam>
    /// <param name="targetDelegate">An expression identifying the target method without invoking it.</param>
    /// <param name="configure">Optional configuration for the generated job description.</param>
    /// <returns>The same collection, allowing additional registrations to be chained.</returns>
    public JobDescriptionCollection Add<T>(Expression<Func<T, Delegate>> targetDelegate, Action<IJobDescriptionBuilder>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(targetDelegate);

        var targetMethod = ResolveMethodCall(targetDelegate)
            ?? throw new InvalidOperationException("Could not resolve method from expression.");

        return Add(CreateDescription(null, targetMethod, configure));
    }

    /// <summary>Reads a registered job description by its identifier.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <returns>The registered job description.</returns>
    /// <exception cref="JobNotFoundException">Thrown when no job with the identifier is registered.</exception>
    public JobDescription Read(string jobId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);

        if (!jobDescriptions.TryGetValue(jobId, out var jobDescription))
        {
            throw new JobNotFoundException(jobId);
        }

        return jobDescription;
    }

    /// <summary>Finds a registered job description by its identifier.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <returns>The registered job description, or <see langword="null"/> when no job with the identifier is registered.</returns>
    public JobDescription? Find(string jobId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);

        return jobDescriptions.TryGetValue(jobId, out var jobDescription) ? jobDescription : null;
    }

    /// <summary>Reads all registered job descriptions.</summary>
    /// <returns>A snapshot of all registered job descriptions.</returns>
    public IReadOnlyCollection<JobDescription> ReadAll()
    {
        return jobDescriptions.Values.ToArray();
    }

    /// <summary>Removes a job description from the collection.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <returns><see langword="true"/> when the job description was registered and has been removed.</returns>
    public bool Remove(string jobId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);

        return jobDescriptions.Remove(jobId);
    }

    private static JobDescription CreateDescription(object? targetObject, MethodInfo targetMethod, Action<IJobDescriptionBuilder>? configure)
    {
        var jobDescription = new JobDescription(Guid.NewGuid().ToString(), targetObject, targetMethod);

        configure?.Invoke(new JobDescriptionBuilder(jobDescription));
        return jobDescription;
    }

    private static MethodInfo? ResolveMethodCall(Expression expression)
    {
        var currentExpression = expression;

        while (true)
        {
            // The compiler wraps lambda expressions in a LambdaExpression.
            if (currentExpression is LambdaExpression lambdaExpression)
            {
                // We are interested in the function body.
                currentExpression = lambdaExpression.Body;
                continue;
            }

            // The compiler can wrap the delegate creation in a UnaryExpression.
            if (currentExpression is UnaryExpression unaryExpression)
            {
                // The operand is expected to be the delegate creation call.
                currentExpression = unaryExpression.Operand;
                continue;
            }

            // When we encounter a MethodCallExpression, we examine its object, which can contain a constant holding the MethodInfo.
            if (currentExpression is MethodCallExpression methodCallExpression)
            {
                currentExpression = methodCallExpression.Object;
            }

            // When we have a ConstantExpression holding a MethodInfo, we can return it.
            if (currentExpression is ConstantExpression constantExpression && constantExpression.Value is MethodInfo method)
            {
                return method;
            }

            return null;
        }
    }
}
