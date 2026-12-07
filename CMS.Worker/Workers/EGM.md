# CMS.Worker.Workers

## Overview
Implements the `OutboxOptions` configuration model and the `OutboxDrainWorker` `BackgroundService` that polls pending transactional outbox jobs in batches, dispatches each job via an optional `IOutboxJobProcessor`, and records completions or failures with bounded backoff retries.

## Interface
- `[OutboxDrainWorker.cs:OutboxOptions]`: Sealed options class (`SectionName = "Outbox"`) with `RunEmbeddedInApi` (`bool`), `PollingIntervalSeconds` (`30`), `BatchSize` (`20`), `LockDurationSeconds` (`120`), and `WorkerId` (`"cms-worker-default"`).
- `[OutboxDrainWorker.cs:OutboxDrainWorker]`: Sealed `BackgroundService` with constructor overloads accepting `IOutboxRepository`, `IOptionsMonitor<OutboxOptions>`, `IOptions<DatabaseOptions>`, `ILogger<OutboxDrainWorker>`, and optional `IOutboxJobProcessor?` (`[ActivatorUtilitiesConstructor]`).
- `[OutboxDrainWorker.cs:OutboxDrainWorker.ExecuteAsync(CancellationToken)]`: Runs the background polling loop or idles indefinitely when `RunEmbeddedInApi` is true.
- `[OutboxDrainWorker.cs:OutboxDrainWorker.DrainOnceAsync(CancellationToken)]`: Claims up to `options.BatchSize` pending outbox jobs, processes each job, marks complete/failed, and returns the count of claimed jobs.

## Invariants
- Constructor enforces `ArgumentNullException.ThrowIfNull` on `outboxRepository`, `outboxOptions`, `databaseOptions`, and `logger` (`jobProcessor` is optional).
- `ExecuteAsync`: when `initialOptions.RunEmbeddedInApi` is true, sleeps via `Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken)` without polling; otherwise clamps `PollingIntervalSeconds <= 0` to `30` seconds, executes an immediate `DrainOnceSafeAsync`, and continues via `PeriodicTimer`.
- `DrainOnceAsync`: returns `0` immediately when `options.RunEmbeddedInApi` is true or `_databaseOptions.Value.DefaultConnection` is null or whitespace; falls back `workerId` to `Environment.MachineName` when `options.WorkerId` is null or whitespace.
- Retry backoff on non-cancellation `Exception`: computes `retrySeconds = Math.Min(3600, 60 * Math.Max(1, job.AttemptCount))` (60s minimum, 3600s cap) and calls `MarkFailedAsync`.
- `DrainOnceSafeAsync` swallows `OperationCanceledException` when `cancellationToken.IsCancellationRequested` and catches/logs unhandled exceptions so the periodic timer loop remains alive.

## Side Effects
- Reads and mutates outbox job state via `IOutboxRepository` (`ClaimBatchAsync`, `MarkCompleteAsync`, `MarkFailedAsync`).
- Invokes external notification dispatch side effects via `IOutboxJobProcessor.ProcessJobAsync` when registered.
- Emits structured diagnostic logs via `ILogger<OutboxDrainWorker>`.
- Runs a background `PeriodicTimer` (or an infinite `Task.Delay` when embedded in API).

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
