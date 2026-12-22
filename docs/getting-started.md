# Getting started

Invokable.Core is registered through the standard Microsoft dependency-injection container. The library does not scan assemblies automatically; registrations remain visible in application startup code.

## Register the library

```csharp
services.AddInvokable(builder =>
{
	builder.ConfigureJobs(jobs =>
	{
		jobs.Add<MyWorker>(worker => worker.RunAsync);
	});
});
```

`AddInvokable` registers the core services and gives the configuration callback an `IInvokableConfigurationBuilder`. Jobs are registered on a `JobDescriptionCollection` through `ConfigureJobs`; modules, conditions, middleware, feature factories, and event handlers can all be added through that builder as well.

## Define and execute a job

A job points to a target object and a target method. The method may be synchronous or asynchronous.

```csharp
public sealed class MyWorker
{
	public string Run() => "done";

	public async Task<string> RunAsync(CancellationToken cancellationToken)
	{
		await Task.Delay(10, cancellationToken);
		return "done";
	}
}
```

```csharp
var job = jobService.Add<MyWorker>(worker => worker.RunAsync);
var jobTask = await jobService.ExecuteAsync(job, cancellationToken);

// Execution continues in the background. Wait for it when the result is needed:
await jobTask.Task;
```

`ExecuteAsync` signals the execution and returns immediately with the job task handle. The handle is updated live while the execution runs, its `Task` property completes when the lifecycle has finished, and its `CancellationToken` is the token the execution runs under. Every execution is recorded and can be queried through `IJobTaskService`.

## Configure a job

The job identifier is part of the registration — `Add` takes it as its first argument. The optional job-description callback chooses the lifetime used for an automatically created target object.

```csharp
var job = jobService.Add(
	"worker-run",
	worker => worker.RunAsync,
	description => description
		.AsScoped());
```

Use `AsScoped` when a fresh target object should be created for each execution. Use `AsSingleton` when the same automatically created target object should be reused for that job. Explicit target objects remain owned by the caller.

The stable identifier also enables lookups after registration. `jobService.Read("worker-run")` returns the registered job and throws `JobNotFoundException` when the identifier is unknown, while `jobService.Find` returns `null` instead.

## Complete example

The following example can be used as a small console-application starting point. It registers a dependency, configures Invokable.Core, creates a job, executes it, and prints the result and execution metadata.

```csharp
using Invokable;
using Invokable.Configuration;
using Invokable.Pipeline;
using Invokable.Service;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddSingleton<IClock, SystemClock>();

services.AddInvokable(builder =>
{
    builder.AddExecutionMiddleware<ConsoleLoggingMiddleware>();
});

using var provider = services.BuildServiceProvider();
var jobService = provider.GetRequiredService<IJobService>();

var job = jobService.Add(
    "daily-report",
    worker => worker.CreateReportAsync,
    description => description
        .AsScoped());

var jobTask = await jobService.ExecuteAsync(job);
await jobTask.Task;

Console.WriteLine($"Status: {jobTask.Status.Status}");
Console.WriteLine($"Result: {jobTask.Result}");
Console.WriteLine($"JobTaskId: {jobTask.JobTaskId}");
Console.WriteLine($"Duration: {jobTask.TotalDuration}");

public interface IClock
{
    DateTime UtcNow { get; }
}

public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}

public sealed class ReportWorker
{
    public async Task<string> CreateReportAsync(
        IClock clock,
        IJobExecutionContext executionContext,
        CancellationToken cancellationToken)
    {
        await Task.Delay(10, cancellationToken);
        return $"Report created at {clock.UtcNow:O} for {executionContext.JobTask.Job.Name}.";
    }
}

public sealed class ConsoleLoggingMiddleware : IExecutionMiddleware
{
    public async Task InvokeAsync(
        IExecutionPipelineContext context,
        AsyncExecutionDelegate next)
    {
        Console.WriteLine("Pipeline started.");
        await next();
        Console.WriteLine("Pipeline finished.");
    }
}
```

The example demonstrates the important pieces working together: the target object is created through the scoped service provider, method parameters are resolved from dependency injection or the execution context, the cancellation token is passed to the target method, and the result is stored on `IJobTask`.

## Where to go next

Read [Core concepts](concepts.md) to understand the job model, or continue with [Configuration and jobs](configuration-and-jobs.md) for all registration options.
