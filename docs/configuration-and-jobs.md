# Configuration and jobs

The fluent configuration builder keeps registrations explicit and composable.

## Adding jobs

Jobs can be registered from a `JobDescription`, a delegate, or an expression-based target selector.

```csharp
builder.AddJob<MyWorker>(worker => worker.RunAsync, description =>
{
	description.Id("worker-run").AsScoped();
});
```

The same job can later be created through `IJobService` and executed when the application needs it.

## Method results

Invokable.Core understands ordinary return values as well as `Task`, `Task<T>`, `ValueTask`, and `ValueTask<T>`. The completed value of a generic asynchronous method is stored in `IJobTask.Result`.

The execution service invokes asynchronous methods directly and awaits them. It does not wrap asynchronous work in an unnecessary `Task.Run`.

## Parameter resolution

Target-method parameters are resolved in this order:

1. `IJobExecutionContext` and compatible context types;
2. `CancellationToken`;
3. the current scoped service provider.

A nullable parameter may remain `null` when no service is registered. An unresolved non-nullable parameter causes the job to fail before the target method is invoked, with a `JobParameterResolutionException`.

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
