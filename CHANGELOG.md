# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.1.0] — planned

### Added

- `Invokable.Abstractions` — the contracts of the job runtime: job and job-task models, the registry contracts, the builder DSL, the extension points (conditions, middleware, features, modules, events), and the storage contracts — the store interfaces and records for job definitions, features, tasks, and journal entries in the `Invokable.Storages` namespaces.
- `Invokable` — the runtime implementation: synchronous and asynchronous job execution with fire-and-forget signalling, dependency injection for target-method parameters, arguments per execution and per job, execution conditions, ordered immutable middleware, a concurrency limit per job with an optional FIFO queue, timeouts, scoped and singleton target-object lifetimes, cancellation and application-shutdown support, a job registry, recorded job tasks, a per-task journal, typed extension events, and structured logging.
