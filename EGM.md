# CollegeManagementSystem Blueprint

## System Overview
Modular multi-tier College Management System (CMS) organized into 14 vertical ERP and self-service Portal modules (`auth`, `mst`, `adm`, `sis`, `fac`, `tt`, `att`, `exam`, `fee`, `lib`, `ht`, `comm`, `Portal`, `audit`/`logging`/`Reports`). The solution pairs an ASP.NET MVC 5 (`.NET Framework 4.8`) thin BFF web tier (`CMS.Web`) with an ASP.NET Core 10 LTS REST API (`CMS.Api`), `.NET 10 LTS` business logic (`CMS.Business`), stored-procedure-only ADO.NET persistence (`CMS.DataAccess`), zero-NuGet `.NET Standard 2.0` shared DTO contracts (`CMS.Models`), an outbox background worker (`CMS.Worker`), a classic SSDT SQL Server database (`CMS.Database`), and repository guardrail/DB sync tooling (`scripts`).

For human onboarding, team module ownership, and project workflow docs, see [README.md](./README.md).

## Subdirectories & System Boundaries
- `CMS.Web`: [./CMS.Web/EGM.md](./CMS.Web/EGM.md) - ASP.NET MVC 5 (`.NET Framework 4.8`) thin BFF presentation shell holding JWT/refresh tokens in `InMemoryTokenVault` behind an OWIN `CMS.Session` cookie and proxying all API requests to `CMS.Api` across 14 Areas.
- `CMS.Api`: [./CMS.Api/EGM.md](./CMS.Api/EGM.md) - ASP.NET Core 10 LTS REST API (`/api/v1/`), wiring Serilog, JWT Bearer authentication, RBAC policies, FluentValidation, `ProblemDetails`, readiness/liveness health checks, and 14 domain controllers.
- `CMS.Business`: [./CMS.Business/EGM.md](./CMS.Business/EGM.md) - `.NET 10 LTS` domain services enforcing RBAC/IDOR ownership via `ICurrentUserContext`, cross-module integration (`IStudentEnrolmentService`, `IFeeDuesGateway`, `IFeeDemandIssuer`), audit logging, outbox queueing, and ClosedXML/QuestPDF generation.
- `CMS.DataAccess`: [./CMS.DataAccess/EGM.md](./CMS.DataAccess/EGM.md) - `.NET 10 LTS` `Microsoft.Data.SqlClient` repository layer (`ISqlHelper` / `SqlHelper`, `TvpBuilder`, `SqlAppLogWriter`) executing schema-qualified `usp_*` stored procedures only.
- `CMS.Models`: [./CMS.Models/EGM.md](./CMS.Models/EGM.md) - `.NET Standard 2.0` pure DTO, constant, pagination, `ApiEnvelope<T>`, and domain exception library with zero NuGet packages.
- `CMS.Worker`: [./CMS.Worker/EGM.md](./CMS.Worker/EGM.md) - Standalone `.NET 10 LTS` `BackgroundService` (`OutboxDrainWorker`) draining `[comm].[OutboxJobs]` unless embedded in `CMS.Api`.
- `CMS.Database`: [./CMS.Database/EGM.md](./CMS.Database/EGM.md) - Classic SSDT (`Sql150`) project housing 14 domain schemas, yearly `PS_AuditLog_Yearly` partitioning, least-privilege roles (`cms_app`, `cms_log_writer`), sequences/TVPs, stored procedures, and 14 idempotent seed scripts.
- `scripts`: [./scripts/EGM.md](./scripts/EGM.md) - PowerShell 5.1 operational scripts for LocalDB `.dacpac` build/publish (`sync-local-db.ps1`) and 10-check engineering guardrail enforcement (`verify-guardrails.ps1`).

## Global Invariants
- Zero direct database access from presentation: `CMS.Web` never references `Microsoft.Data.SqlClient` and communicates exclusively over HTTP via `CmsApiClientFactory.Instance` to `CMS.Api`.
- Stored-procedure-only data access: `CMS.DataAccess` (`SqlHelper`) enforces `CommandType.StoredProcedure` matching `schema.usp_<Name>` with zero Entity Framework, Dapper, NHibernate, Hangfire, or dynamic inline SQL.
- Least-privilege SQL isolation: application runtime executes `usp_*` procedures under `cms_app` (`EXECUTE`-only), while `SqlAppLogWriter` routes batched `logging.usp_LOG_AppLogs_BulkInsert` TVP writes via `cms_log_writer`.
- Shared contract purity: `CMS.Models` targets `netstandard2.0` with zero NuGet packages and zero `DateOnly`/`TimeOnly`/`System.Text.Json` dependencies so both `.NET Framework 4.8` (`CMS.Web`) and `.NET 10` projects consume identical DTOs.
- Cross-module coupling boundary: Admissions -> SIS enrolment flows through `IStudentEnrolmentService`, Exams/Library/HostelTransport -> Fees flows through `IFeeDuesGateway` and `IFeeDemandIssuer`, and notifications/audits flow through `INotificationDispatcher` and `IAuditService`.
- Repository guardrails: no `.slnx` solution files, no tracked secrets, zero emojis/Unicode dingbats, no `/// <summary>` XML comments, mandatory `Author`/`Date`/`Purpose` file headers on `CMS.*` `.cs`/`.sql` files, and synchronized `.csproj`/`.sqlproj` Area/Schema registrations.

## Global Side Effects
- Mutates SQL Server database `CMS_Dev` (14 domain schemas, `audit.AuditLog` yearly partitions, `fee.SeqReceiptNumber`, `[comm].[OutboxJobs]`, and `logging.AppLogs`) via stored procedures and SSDT `.dacpac` deployments.
- Writes uploaded admissions verification files under local quarantine storage (`App_Data/QuarantineUploads`), maintains in-memory OWIN token vault and browser `localStorage`/`sessionStorage` state in `CMS.Web`, and optionally dispatches outbound SMTP emails or SMS sandbox logs via `CMS.Worker` / `EmbeddedOutboxHostedService`.

## System Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/verify-guardrails.ps1`
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1 -ProvisionDevLogins`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
