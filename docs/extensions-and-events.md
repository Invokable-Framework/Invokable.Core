# Modules and events

Invokable.Core is designed to be extended without assembly scanning or hidden conventions.

## Modules

A module implements `IInvokableModule` and contributes services first, then Invokable registrations.

```csharp
public sealed class ReportingModule : IInvokableModule
{
	public string Name => "Reporting";

	public void ConfigureServices(IServiceCollection services)
	{
		services.AddSingleton<IReportStore, ReportStore>();
	}

	public void Configure(IInvokableConfigurationBuilder builder)
	{
		builder.AddExecutionMiddleware<ReportingMiddleware>();
	}
}
```

Register it explicitly:

```csharp
services.AddInvokable(builder =>
{
	builder.AddInvokableModule<ReportingModule>();
});
```

Module names must be non-empty and unique. Configuration failures are exposed as `InvokableConfigurationException` while preserving the original exception as the inner exception.

### Auto-discovery

A module that carries the `InvokableModuleAutoDiscoverOptIn` attribute loads without an explicit registration — `AddInvokable` scans the referenced assemblies at the end of the configuration and applies every attributed module:

```csharp
[InvokableModuleAutoDiscoverOptIn]
public sealed class ReportingModule : IInvokableModule
{
	// ...
}
```

A module type is applied at most once: the discovery skips modules that were registered explicitly, and a repeated explicit registration is ignored (first wins). Modules without the attribute load only through `AddInvokableModule`; assemblies that are not referenced by the application are not scanned — a plugin loaded at runtime registers itself explicitly.

## Typed events

The event system is intentionally open-ended. Extensions can define their own event type and handler without changing the core library.

```csharp
public sealed record ReportCreated(string ReportId) : IInvokableEvent;

public sealed class ReportCreatedHandler : IInvokableEventHandler<ReportCreated>
{
	public Task HandleAsync(
		ReportCreated @event,
		CancellationToken cancellationToken = default)
	{
		return Task.CompletedTask;
	}
}
```

Register the handler with `AddEventHandler<ReportCreated, ReportCreatedHandler>()`. Built-in job lifecycle events use the same publisher. Handler failures are logged and do not replace the outcome of the job execution.

The event catalog and the pipeline and condition catalogs expose read-only registration information for diagnostics and administration views.

## Developing an extension library

An extension library is its own repository and references `Invokable.Abstractions` as a NuGet package. During development under the umbrella solution (`Invokable.Net.slnx`) the local projects are used instead — the switch is automatic through `Directory.Build.props` inheritance:

```xml
<!-- Invokable.Retry.csproj -->
<ItemGroup Condition="'$(UseLocalInvokable)' == 'true'">
	<!-- Development under the umbrella solution: local projects. -->
	<ProjectReference Include="..\Invokable.Core\src\Invokable.Abstractions\Invokable.Abstractions.csproj" />
</ItemGroup>

<ItemGroup Condition="'$(UseLocalInvokable)' != 'true'">
	<!-- Standalone repository builds and CI: NuGet packages. -->
	<PackageReference Include="Invokable.Abstractions" Version="0.1.0" />
</ItemGroup>
```

- Opening the umbrella solution sets `UseLocalInvokable=true` through the `Directory.Build.props` at the solution root — Core changes take effect immediately.
- Building the extension repository standalone does not see that file — NuGet packages are used.
- Until `Invokable.Abstractions` is published to nuget.org, standalone restores need a local folder feed: pack the abstractions into a local folder and list it as a source in a `nuget.config` of the extension.

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
	<packageSources>
		<add key="local" value="./local-feed" />
		<add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
	</packageSources>
</configuration>
```

The folder is not part of the repository; an empty folder source makes restore fall back to nuget.org.

For attaching per-job and application-wide configuration that persists automatically, see [Features](features.md).
