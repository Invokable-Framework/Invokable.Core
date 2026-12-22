using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;

namespace Invokable.Configuration;

/// <summary>Collects job descriptions during configuration. The registered descriptions are materialized into the job service at startup.</summary>
/// <remarks>Descriptions are stored by instance; the identifier is assigned at registration and immutable, so the materialization always sees the final identifier.</remarks>
public class JobDescriptionCollection
{
    private readonly List<JobDescription> jobDescriptions = new List<JobDescription>();

    /// <summary>Registers an existing job description and returns a builder to configure it fluently.</summary>
    /// <param name="jobDescription">The description containing the target method and job options.</param>
    /// <returns>A builder for the registered description; mutations apply to the stored instance.</returns>
    /// <exception cref="InvalidOperationException">Thrown when a job with the identifier is already registered.</exception>
    public IJobDescriptionBuilder Add(JobDescription jobDescription)
    {
        ArgumentNullException.ThrowIfNull(jobDescription);

        if (jobDescriptions.Any(item => item.Id == jobDescription.Id))
        {
            throw new InvalidOperationException($"A job with the ID '{jobDescription.Id}' is already registered.");
        }

        jobDescriptions.Add(jobDescription);
        return new JobDescriptionBuilder(jobDescription);
    }

    /// <summary>Registers a job under the supplied identifier from a delegate and returns a builder to configure it fluently. The delegate target becomes the explicit target object.</summary>
    /// <param name="jobId">The stable identifier of the job; the display name follows it until it is customized.</param>
    /// <param name="targetDelegate">The delegate whose method will be invoked.</param>
    /// <returns>A builder for the registered description; mutations apply to the stored instance.</returns>
    /// <exception cref="InvalidOperationException">Thrown when a job with the identifier is already registered.</exception>
    public IJobDescriptionBuilder Add(string jobId, Delegate targetDelegate)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);
        ArgumentNullException.ThrowIfNull(targetDelegate);

        return Add(CreateDescription(jobId, targetDelegate.Target, targetDelegate.Method));
    }

    /// <summary>Registers a job under the supplied identifier whose target method is selected through an expression and returns a builder to configure it fluently.</summary>
    /// <param name="jobId">The stable identifier of the job; the display name follows it until it is customized.</param>
    /// <typeparam name="T">The target-object type referenced by the expression.</typeparam>
    /// <param name="targetDelegate">An expression identifying the target method without invoking it.</param>
    /// <returns>A builder for the registered description; mutations apply to the stored instance.</returns>
    /// <exception cref="InvalidOperationException">Thrown when a job with the identifier is already registered.</exception>
    public IJobDescriptionBuilder Add<T>(string jobId, Expression<Func<T, Delegate>> targetDelegate)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);
        ArgumentNullException.ThrowIfNull(targetDelegate);

        var targetMethod = ResolveMethodCall(targetDelegate)
            ?? throw new InvalidOperationException("Could not resolve method from expression.");

        return Add(CreateDescription(jobId, null, targetMethod));
    }

    /// <summary>Reads a registered job description by its identifier.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <returns>The registered job description.</returns>
    /// <exception cref="JobNotFoundException">Thrown when no job with the identifier is registered.</exception>
    public JobDescription Read(string jobId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);

        return Find(jobId) ?? throw new JobNotFoundException(jobId);
    }

    /// <summary>Finds a registered job description by its identifier.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <returns>The registered job description, or <see langword="null"/> when no job with the identifier is registered.</returns>
    public JobDescription? Find(string jobId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);

        return jobDescriptions.FirstOrDefault(item => item.Id == jobId);
    }

    /// <summary>Reads all registered job descriptions.</summary>
    /// <returns>A snapshot of all registered job descriptions.</returns>
    public IReadOnlyCollection<JobDescription> ReadAll()
    {
        return jobDescriptions.ToArray();
    }

    /// <summary>Removes a job description from the collection.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <returns><see langword="true"/> when the job description was registered and has been removed.</returns>
    public bool Remove(string jobId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);

        var jobDescription = Find(jobId);
        return jobDescription is not null && jobDescriptions.Remove(jobDescription);
    }

    /// <summary>Creates a job description with the supplied identifier.</summary>
    private static JobDescription CreateDescription(string jobId, object? targetObject, MethodInfo targetMethod)
    {
        return new JobDescription(jobId, targetObject, targetMethod);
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
