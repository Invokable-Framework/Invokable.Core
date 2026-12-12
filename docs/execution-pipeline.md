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

## Cancellation

Both conditions and middleware receive cancellation through the execution flow. A cancellation request stops processing and marks the task as `Cancelled` where appropriate.

The pipeline also records the duration of the complete pipeline and each middleware step at `Debug` level.
