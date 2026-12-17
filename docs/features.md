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
REST API:

```csharp
public sealed class ReportingService
{
	private readonly IJobFeatureService jobFeatures;

	public ReportingService(IJobFeatureService jobFeatures)
	{
		this.jobFeatures = jobFeatures;
	}

	public Task<RetryOptions?> GetRetryOptions(string jobId)
	{
		return jobFeatures.GetFeatureAsync<RetryOptions>(jobId);
	}
}
```

`IJobFeatureService` reads job-scoped features by job identifier.
`IGlobalFeatureService` reads the global features of the application. Both
serve the attached configuration directly — and the persisted configuration
when a storage is enabled.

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
- After a restart the features are restored from the database, and the feature
  factories run again over the restored configuration.

## Conventions

- The feature key is the full name of the feature type
  (`typeof(TFeature).FullName`). `AddFeature<TFeature>` attaches by type;
  other keys of the feature dictionary are not persisted.
- Feature options must be JSON-serializable.
- Global features are attached before `UseStorage` — the storage captures the
  features of the builder at that point.
- Runtime changes of features (a set/remove API on the feature services) are a
  planned extension of this round.
