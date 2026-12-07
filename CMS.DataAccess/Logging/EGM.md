# CMS.DataAccess/Logging

## Overview
Provides the dedicated batch log-writer abstraction and Table-Valued Parameter (TVP) stored-procedure implementation for structured application logging (`logging` schema), isolating log writes to least-privilege `cms_log_writer` credentials per CR #3.

## Interface
- `[SqlAppLogWriter.cs:AppLogRecord]` - Log entry POCO carrying `Message`, `MessageTemplate`, `Level`, `TimeStamp`, `Exception`, `Properties`, `CorrelationId`, `UserId`, `SourceContext`, and `RequestPath`.
- `[SqlAppLogWriter.cs:ISqlAppLogWriter]` - Contract exposing `WriteBatchAsync(IEnumerable<AppLogRecord> logs, CancellationToken cancellationToken = default)`.
- `[SqlAppLogWriter.cs:SqlAppLogWriter]` - Sealed implementation defining `BulkInsertStoredProcedure` (`logging.usp_LOG_AppLogs_BulkInsert`) and `TvpTypeName` (`logging.AppLogTableType`), executing TVP batch inserts via `ISqlHelper`.

## Invariants
- `SqlAppLogWriter` requires non-null `ISqlHelper` and `IOptions<DatabaseOptions>` at construction.
- `WriteBatchAsync` rejects null `logs` and immediately returns `0` for an empty collection without opening a SQL connection.
- `AppLogSchema` column order and SQL types (`Message`, `MessageTemplate`, `Level`, `TimeStamp` `DateTime2(3)`, `Exception`, `Properties`, `CorrelationId`, `UserId`, `SourceContext`, `RequestPath`) must match `[logging].[AppLogTableType]`.
- `WriteBatchAsync` uses `DatabaseOptions.LogWriterConnection` when non-blank, falling back to `DatabaseOptions.DefaultConnection` only when omitted.

## Side Effects
- Bulk-inserts application log batches into `[logging].[AppLogs]` via `logging.usp_LOG_AppLogs_BulkInsert` using the dedicated log-writer connection.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
