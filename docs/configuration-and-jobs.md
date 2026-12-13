# Configuration and jobs

The fluent configuration builder keeps registrations explicit and composable.

## Adding jobs

Jobs are registered on a `JobDescriptionCollection` through `ConfigureJobs`. The registered descriptions are materialized into the job service when the application builds its service provider.

```csharp
services.AddInvokable(builder =>
{
	builder.ConfigureJobs(jobs =>
	{
		jobs.Add<MyWorker>(worker => worker.RunAsync, description =>
		{
			description.Id("worker-run").AsScoped();
		});
	});
});
```

The collection supports the same registration shapes as the job service: an existing `JobDescription`, a delegate (whose target becomes the explicit target object), and an expression-based target selector. It also exposes `Read`, `Find`, `ReadAll`, and `Remove` for the configured descriptions and rejects duplicate identifiers.

## Reading and removing jobs

Registered jobs can be looked up through `IJobService` by their identifier:

```csharp
var job = jobService.Read("worker-run");   // throws JobNotFoundException when the identifier is not registered
var found = jobService.Find("worker-run"); // returns null when the identifier is not registered
var all = jobService.ReadAll();            // snapshot of all registered jobs
```

`Remove` unregisters a job and returns whether it was registered:

```csharp
var removed = jobService.Remove("worker-run");
```

Removing a job does not dispose a cached singleton target object; the target-object cache retains ownership until it is disposed.

## Method results

Invokable.Core understands ordinary return values as well as `Task`, `Task<T>`, `ValueTask`, and `ValueTask<T>`. The completed value of a generic asynchronous method is stored in `IJobTask.Result`.

The execution service invokes asynchronous methods directly and awaits them. It does not wrap asynchronous work in an unnecessary `Task.Run`.

## Parameter resolution

Target-method parameters are resolved in this order:

1. explicit execution arguments and job default arguments, matched by parameter name;
2. `IJobExecutionContext` and compatible context types;
3. `CancellationToken`;
4. the current scoped service provider.

Default arguments are configured fluently on the job description and are validated against the target method at registration time:

```csharp
services.AddInvokable(builder =>
{
	builder.ConfigureJobs(jobs =>
	{
		jobs.Add<OrderProcessor>(processor => processor.ProcessAsync, description =>
		{
			description.Id("order-processor")
				.Parameter("priority", Priority.Normal)
				.Parameter("retryCount", 3);
		});
	});
});
```

Each execution can override individual parameters; the remaining parameters keep their default values:

```csharp
var jobTask = await jobService.ExecuteAsync(job, arguments: new Dictionary<string, object?>
{
	["priority"] = Priority.High
});
```

The effective argument values of an execution (defaults merged with the explicit arguments) are recorded on `IJobTask.Arguments`. An argument name without a matching parameter is rejected with a `JobArgumentMismatchException`; a value that is not assignable to the parameter type fails the execution. A nullable parameter may remain `null` when no argument, default, or service is supplied. An unresolved non-nullable parameter causes the job to fail before the target method is invoked, with a `JobParameterResolutionException`.

```csharp
public Task<string> RunAsync(
	IJobExecutionContext context,
	IWorkerDependency dependency,
	CancellationToken cancellationToken)
{
	// All three values are supplied by Invokable.Core.
	return dependency.RunAsync(context.JobTask.Job.Name, cancellationToken);
}
```

## Target-object lifetimes

When no explicit target object is supplied, Invokable.Core creates one through dependency injection.

- `Scoped` creates and disposes an instance for each execution.
- `Singleton` reuses one instance for the job and disposes it when the cache is disposed.

If a target object is passed explicitly, Invokable.Core does not take ownership of it and does not dispose it.
