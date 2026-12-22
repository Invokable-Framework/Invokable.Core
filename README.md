# Invokable.Core

[![CI](https://github.com/Invokable-Framework/Invokable.Core/actions/workflows/ci.yml/badge.svg)](https://github.com/Invokable-Framework/Invokable.Core/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/v/Invokable.svg)](https://www.nuget.org/packages/Invokable/)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

Invokable.Core is a small, extensible job-execution library for .NET. It turns ordinary methods into invokable jobs while keeping the execution flow explicit and easy to extend.

## Who is it for?

Invokable.Core is aimed at developers who need to execute selected parts of their application in a controlled and observable way. It is a good fit when a method should run with a defined lifecycle, dependency-injection scope, cancellation behavior, conditions, middleware, logging, and a result that can be inspected afterwards.

The library is especially useful when execution itself is the important concern and the application should decide when and why a job runs. It does not impose a scheduler, message broker, persistence layer, or distributed worker model on the application.

## Extend the execution model

Invokable.Core is not directly compatible with other APIs. Its strength is the deliberately open execution model: extensions and modules can add the capabilities that a specific application needs without forcing those capabilities into the core library.

For example, an extension can provide scheduling, durable storage, retries, distributed dispatching, authorization, metrics, or an administration surface. Conditions, middleware, modules, typed events, feature factories, and diagnostic catalogs provide the integration points for these additions while the core remains focused on controlled method execution.

This approach does not try to turn Invokable.Core into a replacement for every other library. Instead, it provides a clear foundation that developers can adapt when the application requires behavior that is not part of the core execution model.

The library provides:

- synchronous and asynchronous job execution with fire-and-forget signalling;
- dependency injection for target-method parameters, including the job logger;
- arguments per execution and default arguments per job;
- execution conditions and ordered, immutable middleware;
- a concurrency limit per job with an optional FIFO queue;
- a timeout per job with the `TimedOut` status;
- scoped and singleton target-object lifetimes;
- cancellation, per-execution state, and application-shutdown support;
- a job registry with read, find, list, and remove operations;
- recorded job tasks that can be queried while running and after completion;
- a per-task journal of every log entry;
- features as the extension point for job-level configuration;
- typed extension events;
- structured logging and execution diagnostics.

## Installation

```bash
dotnet add package Invokable
```

The packages target .NET 8.0, 9.0, 10.0, and 11.0. The `Invokable.Abstractions` contracts ship as a separate package and are referenced automatically.

## Quick start

```csharp
var services = new ServiceCollection();

services.AddInvokable(builder =>
{
    builder.ConfigureJobs(jobs =>
    {
        jobs.Add<MyWorker>(worker => worker.RunAsync);
    });
});

using var provider = services.BuildServiceProvider();
var jobService = provider.GetRequiredService<IJobService>();

var job = jobService.Add<MyWorker>(worker => worker.RunAsync);
var jobTask = await jobService.ExecuteAsync(job);

// Execution continues in the background; the task completes when the job has finished.
await jobTask.Task;

Console.WriteLine($"{jobTask.Status.Status}: {jobTask.Result}");
```

A complete introduction is available in [docs/getting-started.md](docs/getting-started.md). The remaining guides explain the execution model, extension points, diagnostics, and testing strategy.


## Documentation

- [Documentation index](docs/index.md)
- [Getting started](docs/getting-started.md)
- [Core concepts](docs/concepts.md)
- [Configuration and jobs](docs/configuration-and-jobs.md)
- [Conditions and pipeline middleware](docs/execution-pipeline.md)
- [Modules and events](docs/extensions-and-events.md)
- [Logging and diagnostics](docs/logging-and-diagnostics.md)
- [Cancellation, lifetimes, and errors](docs/lifecycle-and-errors.md)
- [Testing](docs/testing.md)