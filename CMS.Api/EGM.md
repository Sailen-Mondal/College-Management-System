# CMS.Api

## Overview
ASP.NET Core 10 LTS REST API host and composition root for the College Management System (`/api/v1/`), wiring Serilog logging, Swagger/OpenAPI (non-Production), JWT Bearer authentication, RBAC authorization policies, readiness/liveness health checks, correlation/exception middleware, and all 14 vertical domain modules.

## Interface
- `[Program.cs:Program]` - `public partial class Program` serving as the ASP.NET Core host entrypoint and integration-test entry marker.
- Top-level endpoints mapped in `Program.cs`: controller routes (`MapControllers`), `/health/live`, and `/health/ready`.
- `Controllers`: [./Controllers/EGM.md](./Controllers/EGM.md) - Top-level system ping controller and 14 domain API controller subdirectories.
- `Health`: [./Health/EGM.md](./Health/EGM.md) - Database readiness `IHealthCheck` implementation.
- `Middleware`: [./Middleware/EGM.md](./Middleware/EGM.md) - Correlation ID propagation and RFC 7807 `ProblemDetails` exception-handling middleware.
- `Modules`: [./Modules/EGM.md](./Modules/EGM.md) - Modular DI extension methods registering repositories, services, validators, options, policies, and conditional hosted services.
- `Security`: [./Security/EGM.md](./Security/EGM.md) - HTTP-backed `ICurrentUserContext` claim/scope projection.

## Invariants
- In Production, startup throws `InvalidOperationException` if `Jwt:SigningKey` is null, whitespace, or starts with `"REPLACE_"` (`OrdinalIgnoreCase`); in non-Production, it falls back to `"CMS_Phase0_NonProd_Development_Signing_Key_Min_32_Bytes"`.
- `JwtBearer` `TokenValidationParameters` enforce `ValidateIssuer`, `ValidateAudience`, `ValidateLifetime`, `ValidateIssuerSigningKey`, default `ValidIssuer = "CMS.Api"`, default `ValidAudience = "CMS.Web"`, and `ClockSkew = TimeSpan.FromSeconds(15)`.
- Authorization policy `"RequireAdminStaff"` requires a role in `{SUPER_ADMIN, PRINCIPAL, REGISTRAR}`.
- HTTP pipeline order: `CorrelationIdMiddleware` -> `GlobalExceptionMiddleware` -> Swagger/SwaggerUI (non-Production only) -> `UseHttpsRedirection` (Production or Staging only) -> `UseAuthentication` -> `UseAuthorization` -> `MapControllers`, `/health/live` (`Predicate = _ => false`), and `/health/ready` (`Predicate` checks `"ready"` tag).

## Side Effects
- Loads optional `appsettings.Local.json` (`reloadOnChange: true`) and configures Serilog via `UseSerilog` with `LogContext` enrichment.
- Registers core infrastructure (`HttpContextAccessor`, `ICurrentUserContext`, `AddCmsDataAccess`, `AddCmsBusinessCore`, controllers, Swagger, JWT authentication, authorization policies, `DatabaseReadinessHealthCheck`) and all 14 module extensions (`AddAuthModule`, `AddMasterDataModule`, `AddAdmissionsModule`, `AddStudentsModule`, `AddFacultyModule`, `AddTimetableModule`, `AddAttendanceModule`, `AddExamsModule`, `AddFeesModule`, `AddLibraryModule`, `AddHostelTransportModule`, `AddCommunicationModule`, `AddPortalModule`, `AddReportsModule`).
- Starts the Kestrel web host via `app.Run()`.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
