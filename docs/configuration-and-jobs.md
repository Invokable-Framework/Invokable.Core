# Configuration and jobs

The fluent configuration builder keeps registrations explicit and composable.

## Adding jobs

Jobs are registered on a `JobDescriptionCollection` through `ConfigureJobs`. The registered descriptions are materialized into the job service when the application builds its service provider. The identifier is part of the registration — `Add` takes it as its first argument and returns the job description builder, so the configuration chains directly after the registration:

```csharp
services.AddInvokable(builder =>
{
	builder.ConfigureJobs(jobs =>
	{
		jobs.Add("worker-run", worker => worker.RunAsync)
			.AsScoped();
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
4. the job logger through `ILogger`;
5. the current scoped service provider.

Default arguments are configured fluently on the job description and are validated against the target method at registration time:

```csharp
services.AddInvokable(builder =>
{
	builder.ConfigureJobs(jobs =>
	{
		jobs.Add("order-processor", processor => processor.ProcessAsync)
			.Parameter("priority", Priority.Normal)
			.Parameter("retryCount", 3);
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

## Concurrency and queueing

By default, a job runs in parallel as often as it is signalled. `TaskLimit` restricts the number of parallel executions of a job:

```csharp
services.AddInvokable(builder =>
{
	builder.ConfigureJobs(jobs =>
	{
		jobs.Add("migration", worker => worker.MigrateAsync)
			.TaskLimit(1);
	});
});
```

With `Queueable`, executions that exceed the limit wait in a per-job FIFO queue instead of being rejected. `maxQueue` bounds the number of waiting executions; `0` (the default) means unbounded:

```csharp
jobs.Add("report-generator", worker => worker.GenerateAsync)
	.TaskLimit(2)
	.Queueable();
```

A queued execution keeps its `Pending` status until a slot becomes free, and the gap between `SignalDate` and `StartDate` measures its queue time. `Cancel` on a waiting execution cancels it; it ends as `Cancelled` when it is dequeued. Whether an execution is running or waiting is derived from `JobTaskStatus` (`Running` versus `Pending`).

Queueing requires a concurrency limit; the combination is validated when the job is created. An execution that can neither start nor be queued — a full bounded queue, or a limit without a queue — is skipped: it is recorded with the `Skipped` status and completes immediately, so signalling never throws. Applications that must not lose executions should use an unbounded queue.

The queue service also exposes read-only access to its state: `ReadQueuedTasks(job)` lists the waiting executions in arrival order, `ReadQueueLength(job)` returns their count, and `ReadRunningCount(job)` returns the number of executions that currently hold a concurrency slot.

## Job features

Features are the extension point for job-level configuration. An extension
library hangs fluent methods on the job description builder and stores its
configuration as a feature — see [Features](features.md) for the full picture,
including global features, runtime retrieval, and automatic persistence with
Invokable.Storages.

## Timeouts

A job can limit the duration of its executions through `Timeout`:

```csharp
jobs.Add("report-generator", worker => worker.GenerateAsync)
	.Timeout(TimeSpan.FromMinutes(5));
```

The timeout measures the execution — from the moment it starts (after queueing) until it ends. Conditions, middleware, and the target invocation are all covered; the time an execution waits in the queue is not measured. Asynchronous target methods receive a cancellation token that fires when the timeout elapses, so they abort cooperatively. Synchronous target methods cannot be interrupted; their bookkeeping is closed as `TimedOut` while their thread may still run in the background. Executions that exceed the timeout are recorded with the `TimedOut` status and published as `TimedOut` events.

A timeout requires the target method to accept a `CancellationToken`; the registration fails otherwise. The method must honour the token — asynchronously by passing it on, synchronously by polling — otherwise the execution is recorded as `TimedOut` while its work continues in the background.

Synchronous target methods block one thread-pool thread per running execution. Prefer asynchronous methods for workloads with many concurrent executions.

## Activation

A job is enabled by default. `Disabled` switches the job off: every execution is skipped and recorded with the `Skipped` status and a message that names the disabled state. `Enabled` switches it back on — the methods chain fluently with the rest of the configuration:

```csharp
jobs.Add("maintenance", worker => worker.MaintainAsync)
	.Disabled();
```

The flag belongs to the job configuration and is evaluated natively by the execution engine — before queueing, concurrency limits, and execution conditions. Conditions and middleware are not evaluated for a disabled job. Every trigger produces the same visible outcome: a manual execution from the dashboard or the REST API records a `Skipped` job task instead of running or silently disappearing.

The display name and the enabled state are editable at runtime — through the options dialog of the dashboard and through the REST API. The display name follows the identifier until it is customized through `Name`:

```csharp
jobs.Add("maintenance", worker => worker.MaintainAsync)
	.Name("Nightly maintenance")
	.Disabled();
```

With [Invokable.Storages](../../Invokable.Storages/README.md) enabled, every rename and every switch is written through to the `JobDefinitions` table. At startup the persisted state is restored — **the database wins over the code** for the name and the enabled state. A definition the code no longer contains is stamped with `LastSeenAt` (the moment the restore stopped finding it); the stamp marks it as orphaned and never deletes it. The dashboard surfaces orphaned definitions so they can be removed deliberately.

## Job task cache

Every execution is recorded as a job task and kept in memory. For long-running applications the cache can be limited through the configuration builder:

```csharp
services.AddInvokable(configure =>
{
	configure.ConfigureJobTaskCache(options =>
	{
		options.MaxJobTaskCache = 500;                      // cap the number of cached job tasks
		options.RemoveTasksAfter = TimeSpan.FromHours(24);  // remove finished tasks older than one day
	});
});
```

`MaxJobTaskCache` bounds the total number of job tasks held in memory across all jobs; without a limit the cache is unlimited (the default). When the cache exceeds the limit, the oldest **finished** job tasks are evicted — running and waiting executions are never evicted.

`RemoveTasksAfter` bounds the age of cached job tasks: finished tasks whose signal date is older than the span are removed whenever new executions are recorded. To remove aged tasks without new executions — for example in an idle application — call the removal explicitly on your own schedule:

```csharp
// anywhere in the host application, for example from a periodic background service:
var removed = jobTaskService.RemoveTasksOlderThan(TimeSpan.FromHours(24));
```

The journal buffer of a removed task is discarded with it, and a task that is no longer cached is no longer resolvable through `IJobTaskService` or the REST API. Running and waiting executions are never removed by either mechanism. Durable storage for removed tasks is a separate concern and not part of Invokable.Core.
