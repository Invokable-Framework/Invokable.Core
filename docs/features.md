# Features

Features are the extension point for attaching configuration to jobs and to the
application. An extension library hangs fluent methods on the builders and
stores its configuration as a feature — no entities, no migrations, and no
storage code of its own. With
[Invokable.Storages](../../Invokable.Storages/README.md) enabled, the
configuration survives application restarts automatically.

## Job features

An extension library defines a feature record and a fluent method on the job
description builder:

```csharp
// The extension library:
public sealed record RetryOptions(int MaxAttempts);

public static class RetryBuilderExtensions
{
	public static IJobDescriptionBuilder Retry(this IJobDescriptionBuilder builder, int maxAttempts)
	{
		return builder.AddFeature(new RetryOptions(maxAttempts));
	}
}
```

The application uses the method inside the job configuration:

```csharp
builder.ConfigureJobs(jobs =>
{
	jobs.Add<ReportWorker>(worker => worker.GenerateAsync)
		.Id("report")
		.Retry(3);
});
```

## Global features

Application-wide configuration is attached to the Invokable builder the same
way. Global features are not bound to a job — they carry application-wide
settings an extension wants to persist:

```csharp
services.AddInvokable(builder =>
{
	builder.AddFeature(new RetentionOptions(TimeSpan.FromDays(7)));
});
```

## The feature factory

When the job factory creates a runtime job, it calls the registered feature
factories with the job description and the created job. The factory transfers
the configuration into the services of the extension:

```csharp
public sealed class RetryFeatureFactory : JobFeatureFactory<RetryOptions>
{
	private readonly RetryRegistry registry;

	public RetryFeatureFactory(RetryRegistry registry)
	{
		this.registry = registry;
	}

	public override void ApplyFeature(JobDescription jobDescription, IJob job)
	{
		jobDescription.GetFeature<RetryOptions>(out var options);
		registry.Register(job.Id, options ?? new RetryOptions(1));
	}
}
```

The application registers the factory through dependency injection:

```csharp
builder.AddJobFeatureFactory<RetryFeatureFactory>();
```

Extension services — for example a middleware — read the transferred
configuration from their own registry at execution time. The features
themselves do not appear on the job.

## Reading features at runtime

The feature services return the configuration everywhere — including places
that cannot reach the registry of an extension, such as scoped services or the
REST API. The services keep the features in memory: job-scoped features come
from the job descriptions, global features from the attachments of the
configuration builder. The synchronous variants serve synchronous target
methods that cannot await:

```csharp
public sealed class ReportingService
{
	private readonly IJobFeatureService jobFeatures;

	public ReportingService(IJobFeatureService jobFeatures)
	{
		this.jobFeatures = jobFeatures;
	}

	public RetryOptions? GetRetryOptions(string jobId)
	{
		return jobFeatures.GetFeature<RetryOptions>(jobId);
	}
}
```

`IJobFeatureService` reads job-scoped features by job identifier
(`GetFeatureAsync` / `GetFeature`). `IGlobalFeatureService` reads the global
features of the application (`GetFeatureAsync` / `GetFeature`).

## Feature handles

Inside a job, a feature is available as an injected handle — no service
locator, no job identifier, no async requirement:

```csharp
public sealed class ReportWorker
{
	public void Generate(IFeature<RetryOptions> retry, IJobExecutionContext context)
	{
		context.Logger.LogInformation("Retry attempts: {Attempts}", retry.Feature?.MaxAttempts);
	}
}
```

The parameter resolver recognizes `IFeature<TFeature>` and builds the handle
itself; the value is read eagerly from the in-memory job description at
injection time. The handle is always resolvable — `Feature` is
`default` when the job has no such feature attached.

Constructor injection works the same way, with the global scope: the target
constructor has no job context, so it receives the global features of the
configuration builder.

```csharp
public sealed class CleanupService
{
	public CleanupService(IFeature<RetentionOptions> retention)
	{
		// retention.Feature carries the global retention configuration.
	}
}
```

`IFeature<TFeature>` is a marker — it is deliberately not registered in
dependency injection. Only Invokable injects it, and the injection point
determines the scope:

| Injection point | Scope | Source |
|---|---|---|
| Target-method parameter | Job-scoped | The feature attached to the job description |
| Target constructor | Global | The features attached to the configuration builder |

Targets whose constructors declare no `IFeature<TFeature>` parameter are
created exactly as before.

## Persistence

With [Invokable.Storages](../../Invokable.Storages/README.md) enabled, job
features and global features are persisted automatically:

```csharp
services.AddInvokable(builder =>
{
	builder.AddFeature(new RetentionOptions(TimeSpan.FromDays(7)));  // global — attach before UseStorage
	builder.UseStorage(db => db.UseSqlite("Data Source=invokable.db"));
	builder.ConfigureJobs(jobs =>
	{
		jobs.Add<ReportWorker>(worker => worker.GenerateAsync)
			.Id("report")
			.Retry(3);                                           // job-scoped
	});
});
```

- Job features are written when the job materializes — at startup for
  configured jobs, at `Add` for runtime-registered jobs — and re-written on
  every registration of the same job identifier.
- Global features are written at startup, after the schema is migrated.
- The startup restores the persisted values — **the database wins over the
  code**. A feature key without a persisted value keeps its code value and is
  written to the store once (bootstrap). Runtime changes through the feature
  services are therefore durable across restarts.

With the dashboard, the configuration becomes editable in the browser:
[Invokable.WebService.UI](../../Invokable.WebService.UI/README.md) lets an
extension define configuration dialogs in C#. The dialogs exchange the values
through `Load`/`Submit` callbacks — the framework writes nothing. An extension
that stores its configuration as a feature reads through
`IJobFeatureService` and writes through `IJobFeatureStore`, so a value changed
in the dialog survives application restarts under the same rules as above.

The [Invokable.Trigger](../../Invokable.Trigger/src/Invokable.Trigger.Abstractions/README.md)
extension builds on the same mechanism: its `.Triggers(...)` job configuration
is a feature, so the configured triggers survive application restarts together
with the rest of the job configuration.

## Conventions

- The feature key is the full name of the feature type
  (`typeof(TFeature).FullName`). `AddFeature<TFeature>` attaches by type;
  other keys of the feature dictionary are not persisted.
- Feature options must be JSON-serializable.
- Global features are attached before `UseStorage` — the storage captures the
  features of the builder at that point.
- `IFeature<TFeature>` is a marker and deliberately not registered in
  dependency injection; Invokable injects the handles itself — job-scoped for
  target-method parameters, global for target constructors.
- Runtime changes of features (a set/remove API on the feature services) are a
  planned extension of this round.
