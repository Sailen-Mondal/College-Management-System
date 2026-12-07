# CMS.Worker

## Overview
Standalone `.NET 10` (`net10.0`) Generic Host worker executable responsible for bootstrapping data access, business core, and communication dispatch services and running background outbox processing when not embedded in `CMS.Api`.

## Interface
- `[Program.cs]`: Top-level host entrypoint bootstrapping `Host.CreateApplicationBuilder(args)`, loading optional `appsettings.Local.json` (`reloadOnChange: true`), configuring `OutboxOptions` from `OutboxOptions.SectionName`, registering `AddCmsDataAccess`, `AddCmsBusinessCore`, `AddCommunicationCoreServices`, and `AddHostedService<OutboxDrainWorker>()`, and executing `host.Run()`.
- `./Workers/EGM.md`: Hosted `BackgroundService` (`OutboxDrainWorker`) and `OutboxOptions` configuration for batch outbox claiming and dispatch.

## Invariants
- `appsettings.Local.json` is registered with `optional: true, reloadOnChange: true` so production environments without local overrides still boot cleanly.
- `OutboxOptions` binds from section `OutboxOptions.SectionName` (`"Outbox"`).
- References `CMS.Models`, `CMS.DataAccess`, and `CMS.Business` (see `CMS.Worker.csproj`).

## Side Effects
- Reads `appsettings.Local.json` and standard host configuration files from disk.
- Starts the .NET Generic Host (`host.Run()`), activating `OutboxDrainWorker` (which polls `IOutboxRepository` and dispatches notifications unless `RunEmbeddedInApi` is true).

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
