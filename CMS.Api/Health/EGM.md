# CMS.Api Health

## Overview
ASP.NET Core readiness health check implementation verifying database connectivity through the DataAccess health repository.

## Interface
- `[DatabaseReadinessHealthCheck.cs:DatabaseReadinessHealthCheck]` - implements `IHealthCheck`; constructor `DatabaseReadinessHealthCheck(ISystemHealthRepository healthRepository)`.
- `[DatabaseReadinessHealthCheck.cs:CheckHealthAsync]` - `Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)`.

## Invariants
- Constructor guards `healthRepository` with `ArgumentNullException.ThrowIfNull`.
- Returns `HealthCheckResult.Healthy` (with data keys `"database"` and `"serverTimeUtc"`) only when the returned status object is non-null and `IsHealthy == true`.
- Returns `HealthCheckResult.Unhealthy` when status is null, `IsHealthy` is `false`, or any `Exception` is thrown.

## Side Effects
- Executes `ISystemHealthRepository.CheckHealthAsync(cancellationToken)`, which queries SQL Server via stored procedure `auth.usp_AUTH_HealthCheck`.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
