# Conditions and pipeline middleware

Conditions and middleware provide two different ways to influence execution.

## Execution conditions

An `IExecutionCondition` decides whether a job may proceed. Conditions are grouped through `IExecutionConditionGroup`, and groups are evaluated in registration order.

```csharp
public sealed class BusinessHoursCondition : IExecutionCondition
{
	public Task CheckConditionAsync(
		IExecutionConditionContext context,
		CancellationToken cancellationToken = default)
	{
		if (DateTime.UtcNow.Hour is < 8 or > 18)
		{
			context.SetNotReady("The job may only run during business hours.");
		}

		return Task.CompletedTask;
	}
}
```

When a condition marks the context as not ready, later groups are not evaluated and the job becomes `Skipped`. Exceptions are recorded as failed condition evaluation and prevent the target method from starting.

## Pipeline middleware

`IExecutionMiddleware` wraps the target invocation. Middleware must call `next` exactly once unless it deliberately stops the pipeline through `IExecutionPipelineContext.Stop`.

```csharp
public sealed class AuditMiddleware : IExecutionMiddleware
{
	public async Task InvokeAsync(
		IExecutionPipelineContext context,
		AsyncExecutionDelegate next)
	{
		// Perform work before the target method.
		await next();
		// Perform work after the target method.
	}
}
```

Middleware can declare an ordering dependency with `ExecutionMiddlewareAfterAttribute`. The pipeline validates missing dependencies, self-dependencies, repeated calls to `next`, and cycles.

## Immutability

The pipeline and the condition groups are built once at startup — middleware ordering, cycle detection, and condition resolution happen during registration — and are reused for every execution. The execution graph never changes at runtime; the read-only catalogs expose what is registered.

## Job-specific behaviour

Middleware and conditions run for every execution. A step that should only apply to specific jobs decides this itself: the extension stores its configuration as a feature in the job description, and its feature factory transfers that configuration into the services of the extension. The step reads its configuration from those services and skips itself when the job did not configure the feature:

```csharp
public sealed class RetryMiddleware : IExecutionMiddleware
{
	private readonly RetryRegistry registry;

	public RetryMiddleware(RetryRegistry registry)
	{
		this.registry = registry;
	}

	public async Task InvokeAsync(
		IExecutionPipelineContext context,
		AsyncExecutionDelegate next)
	{
		if (!registry.TryGet(context.ExecutionContext.JobTask.Job.Id, out var options))
		{
			// The job did not configure this feature; the step does not apply.
			await next();
			return;
		}

		// Apply the configured behaviour around the target invocation.
		await next();
	}
}
```

The same pattern applies to conditions: a condition reads its job's configuration and stays ready when the job did not opt in. The job description is the primary place for job-level configuration; services are the runtime source an extension transfers its configuration into. A step whose feature is not configured must call `next` (or stay ready) immediately — the guard belongs at the top of the step.

## Cancellation

Both conditions and middleware receive cancellation through the execution flow. A cancellation request stops processing and marks the task as `Cancelled` where appropriate.

The pipeline also records the duration of the complete pipeline and each middleware step at `Debug` level.
