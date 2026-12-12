using Invokable.Configuration;
using Invokable.Factory;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service;

public sealed class JobService : IJobService
{
    private readonly Dictionary<string, IJob> _jobs = new Dictionary<string, IJob>();
    private readonly ILogger<JobService> logger;
    private readonly IJobFactory jobFactory;
    private readonly IJobTaskService jobTaskService;

    public JobService(ILogger<JobService> logger, IJobFactory jobFactory, IJobTaskService jobTaskService)
    {
        this.logger = logger;
        this.jobFactory = jobFactory;
        this.jobTaskService = jobTaskService;
    }

    public IJob Add(JobDescription jobDescription)
    {
        if (_jobs.ContainsKey(jobDescription.Id))
        {
            throw new InvalidOperationException($"A job with the ID '{jobDescription.Id}' already exists.");
        }

        var job = jobFactory.CreateJob(jobDescription);

        _jobs.Add(jobDescription.Id, job);

        return job;
    }

    public IJob Add<T>(Func<T, Delegate> targetDelegate, Action<IJobDescriptionBuilder>? configure = null)
    {
        var targetMethod = targetDelegate.Method;
        var jobDescription = new JobDescription(Guid.NewGuid().ToString(), null, targetMethod);

        configure?.Invoke(new JobDescriptionBuilder(jobDescription));
        return Add(jobDescription);
    }

    public IJob Add(Delegate targetDelegate, Action<IJobDescriptionBuilder>? configure = null)
    {
        var targetObject = targetDelegate.Target;
        var targetMethod = targetDelegate.Method;
        var jobDescription = new JobDescription(Guid.NewGuid().ToString(), targetObject, targetMethod);

        configure?.Invoke(new JobDescriptionBuilder(jobDescription));
        return Add(jobDescription);
    }

    public IJob Add<T>(Expression<Func<T, Delegate>> targetDelegate, Action<IJobDescriptionBuilder>? configure = null)
    {
        var targetMethod = ResolveMethodCall(targetDelegate) ?? throw new InvalidOperationException("Could not resolve method from expression.");
        var jobDescription = new JobDescription(Guid.NewGuid().ToString(), null, targetMethod);

        configure?.Invoke(new JobDescriptionBuilder(jobDescription));
        return Add(jobDescription);
    }

    public IJobTask Execute(IJob job)
    {
        return jobTaskService.Execute(job);
    }

    public Task<IJobTask> ExecuteAsync(IJob job, CancellationToken cancellationToken = default)
    {
        return jobTaskService.ExecuteAsync(job, cancellationToken);
    }

    private static MethodInfo? ResolveMethodCall(Expression expression)
    {
        var currentExpression = expression;

        while (true)
        {
            // Der TExecutionCondition#-Compiler verpackt Lambda-Ausdrücke in ein LambdaExpression.
            if (currentExpression is LambdaExpression lambdaExpression)
            {
                // Wir sind am Funktionskörper interessiert.
                currentExpression = lambdaExpression.Body;
                continue;
            }

            // Der Compiler kann die Delegaterstellung in einem UnaryExpression verpacken.
            if (currentExpression is UnaryExpression unaryExpression)
            {
                // Der Operand wird als der Delegaterstellungsaufruf erwartet.
                currentExpression = unaryExpression.Operand;
                continue;
            }

            // Wenn wir auf einen MethodCallExpression stoßen, untersuchen wir dessen Objekt, das eine Konstante enthalten kann, die die MethodInfo enthält.
            if (currentExpression is MethodCallExpression methodCallExpression)
            {
                // Das Objekt wird als ein ConstantExpression erwartet, dessen Wert eine MethodInfo ist.
                currentExpression = methodCallExpression.Object;
            }

            // Wenn wir ein ConstantExpression haben, das eine MethodInfo enthält, können wir es zurückgeben.
            if (currentExpression is ConstantExpression constantExpression && constantExpression.Value is MethodInfo method)
            {
                return method;
            }

            return null;
        }
    }
}

