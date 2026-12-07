# CMS.DataAccess/Core

## Overview
Provides the foundational ADO.NET stored-procedure execution engine, SQL parameter and TVP builders, database configuration options, DI registration extension, and database readiness health repository for all `CMS.DataAccess` modules.

## Interface
- `[DataAccessServiceCollectionExtensions.cs:DataAccessServiceCollectionExtensions]` - Exposes `AddCmsDataAccess(IServiceCollection, IConfiguration)` to bind `DatabaseOptions` and register core data-access services.
- `[DatabaseOptions.cs:DatabaseOptions]` - Configuration POCO (`SectionName = "Database"`) holding `DefaultConnection`, `LogWriterConnection`, and `CommandTimeoutSeconds` (default `30`).
- `[ISqlHelper.cs:ISqlHelper]` - Abstraction for `ExecuteNonQueryAsync`, `ExecuteScalarAsync`, `ExecuteSingleAsync`, `ExecuteReaderAsync`, `ExecutePagedAsync`, and `ExecuteInTransactionAsync`.
- `[SqlHelper.cs:SqlHelper]` - Sealed `ISqlHelper` implementation enforcing `CommandType.StoredProcedure` and regex validation (`ValidateStoredProcedureName`) on schema-qualified `usp_<Name>` stored procedures.
- `[SqlParameterHelper.cs:SqlParameterHelper]` - Null-safe factory helpers (`Input`, `InputString`, `InputInt`, `InputBigInt`, `InputBool`, `InputDateTime2`, `OutputInt`, `OutputBigInt`, `Structured`).
- `[SystemHealthRepository.cs:DatabaseHealthStatus]`, `[SystemHealthRepository.cs:ISystemHealthRepository]`, and `[SystemHealthRepository.cs:SqlSystemHealthRepository]` - Readiness probe executing `auth.usp_AUTH_HealthCheck`.
- `[TvpBuilder.cs:TvpBuilder]` - Reusable `SqlDataRecord` builder (`BuildRecords`, `BuildParameter`, `SetNullableString`, `SetNullableInt64`) for Table-Valued Parameters.

## Invariants
- `SqlHelper` rejects any command name that does not match `StoredProcedureNameRegex` (`schema.usp_<Name>` with optional brackets) and always uses `CommandType.StoredProcedure`, preventing inline SQL execution.
- `SqlParameterHelper.Structured` passes `null` when `rows` is null or empty because `Microsoft.Data.SqlClient` rejects empty `SqlDataRecord` collections.
- `SqlHelper.ExecuteInTransactionAsync` opens a `ReadCommitted` transaction and rolls back automatically if the delegate throws.
- `SqlHelper.ExecutePagedAsync` resolves `TotalCount` from a second scalar result set, falling back to `@TotalCount` output parameter or `items.Count`.
- `AddCmsDataAccess` falls back to `ConnectionStrings:DefaultConnection` and `ConnectionStrings:LogWriterConnection` when `DatabaseOptions` fields are empty, and registers `ISqlHelper`, `ISqlAppLogWriter`, and `IOutboxRepository` as Singletons and `ISystemHealthRepository` and `IAuditRepository` as Scoped.

## Side Effects
- Opens `SqlConnection` instances, executes stored procedures and `ReadCommitted` transactions against SQL Server, and registers services into `IServiceCollection`.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
