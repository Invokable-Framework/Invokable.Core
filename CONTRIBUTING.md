# Contributing to Invokable.Core

Thanks for your interest in contributing! Bug reports, feature requests, documentation improvements, and pull requests are all welcome.

## Repository layout

- `src/` — the library projects
- `test/` — the test projects
- `docs/` — the documentation guides

## Prerequisites

- [.NET SDK 11.0](https://dotnet.microsoft.com/download) — the packages target .NET 8.0, 9.0, 10.0, and 11.0.

The repository builds standalone against the published NuGet packages; no additional setup is required.

## Build and test

```bash
dotnet restore Invokable.Core.slnx
dotnet build Invokable.Core.slnx -c Release
dotnet test test/Invokable.Test/Invokable.Test.csproj -c Release
dotnet test test/Invokable.Abstractions.Test/Invokable.Abstractions.Test.csproj -c Release
```

Please add or update tests for every behavior change.

## Pull requests

1. Fork the repository and create a feature branch.
2. Target the **`develop`** branch — `main` receives releases only.
3. Keep pull requests focused; one feature or fix per PR.
4. Add a changelog entry under **[Unreleased]** in `CHANGELOG.md`.
5. Update the documentation when behavior or the public API changes.
6. Make sure the CI workflow passes.

## Issues

- Bug reports: use the **Bug report** template and include a minimal reproduction.
- Feature requests: use the **Feature request** template and describe the problem first — the API sketch comes second.

## Security

Please do not report security vulnerabilities through public issues. See [SECURITY.md](SECURITY.md) for the private reporting process.

## License

By contributing, you agree that your contributions are licensed under the [MIT License](LICENSE).
