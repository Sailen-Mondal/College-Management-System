# CMS.Api Modules

## Overview
Modular ASP.NET Core dependency injection extension classes for all 14 CMS backend modules, wiring SQL repositories, business services, FluentValidation request validators, options bindings, authorization policies, and conditional hosted services.

## Interface
- `[AdmissionsModuleExtensions.cs:AdmissionsModuleExtensions]` - `AddAdmissionsModule(this IServiceCollection services, IConfiguration? configuration = null)`.
- `[AttendanceModuleExtensions.cs:AttendanceModuleExtensions]` - `AddAttendanceModule(this IServiceCollection services, IConfiguration? configuration = null)`.
- `[AuthModuleExtensions.cs:AuthModuleExtensions]` - `AddAuthModule(this IServiceCollection services, IConfiguration? configuration = null)` and authorization policies `RequireSuperAdmin`, `RequireAuditViewer`, `RequireUserManager`.
- `[CommunicationModuleExtensions.cs:CommunicationModuleExtensions]` - `AddCommunicationModule(this IServiceCollection services, IConfiguration? configuration = null)` and authorization policy `RequireCommManage`.
- `[ExamsModuleExtensions.cs:ExamsModuleExtensions]` - `AddExamsModule(this IServiceCollection services, IConfiguration? configuration = null)`.
- `[FacultyModuleExtensions.cs:FacultyModuleExtensions]` - `AddFacultyModule(this IServiceCollection services, IConfiguration? configuration = null)` and authorization policies `RequireFacultyStaffRead`, `RequireHodOrAdmin`, `RequireLeaveApplicant`, `RequireLeaveApprover`, `RequirePayrollAccess`, `RequireStudentFeedbackSubmit`, `RequireFeedbackSummaryAccess`.
- `[FeesModuleExtensions.cs:FeesModuleExtensions]` - `AddFeesModule(this IServiceCollection services, IConfiguration? configuration = null)`.
- `[HostelTransportModuleExtensions.cs:HostelTransportModuleExtensions]` - `AddHostelTransportModule(this IServiceCollection services, IConfiguration? configuration = null)`.
- `[LibraryModuleExtensions.cs:LibraryModuleExtensions]` - `AddLibraryModule(this IServiceCollection services, IConfiguration? configuration = null)`.
- `[MasterDataModuleExtensions.cs:MasterDataModuleExtensions]` - `AddMasterDataModule(this IServiceCollection services, IConfiguration? configuration = null)`.
- `[PortalModuleExtensions.cs:PortalModuleExtensions]` - `AddPortalModule(this IServiceCollection services, IConfiguration? configuration = null)`.
- `[ReportsModuleExtensions.cs:ReportsModuleExtensions]` - `AddReportsModule(this IServiceCollection services, IConfiguration? configuration = null)`.
- `[StudentsModuleExtensions.cs:StudentsModuleExtensions]` - `AddStudentsModule(this IServiceCollection services, IConfiguration? configuration = null)`.
- `[TimetableModuleExtensions.cs:TimetableModuleExtensions]` - `AddTimetableModule(this IServiceCollection services, IConfiguration? configuration = null)` and authorization policies `RequireTimetableRead`, `RequireTimetableStaffRead`, `RequireTimetableConfigManage`, `RequireTimetableScheduleManage`, `RequireTimetableSubstituteRead`.

## Invariants
- All 14 `Add*Module` methods call `ArgumentNullException.ThrowIfNull(services)`.
- `AdmissionsModuleExtensions` uses `TryAddSingleton` for `IFileStorageService` and `IAntivirusScanner` so prior registrations (such as test doubles) are preserved.
- `AuthModuleExtensions` only sets `JwtOptions.SigningKey = JwtOptions.NonProdFallbackSigningKey` when blank or starting with `"REPLACE_"` (`OrdinalIgnoreCase`) in non-Production; forces `AuthPolicyOptions.ExposeDevOtpPreview = false` in Production and defaults it to `true` in non-Production only when unconfigured.
- `AttendanceModuleExtensions`, `FeesModuleExtensions`, and `StudentsModuleExtensions` resolve gateway/reader/enrolment interfaces (`IAttendanceEligibilityReader`, `IFeeDuesGateway`, `IFeeDemandIssuer`, `IStudentEnrolmentService`) to the same scoped service instance (`AttendanceService`, `FeeService`, `StudentService`).
- `CommunicationModuleExtensions` registers `EmbeddedOutboxHostedService` only when `configuration?.GetValue<bool>("Outbox:RunEmbeddedInApi") == true`.
- `AuthModuleExtensions`, `CommunicationModuleExtensions`, `FacultyModuleExtensions`, and `TimetableModuleExtensions` define role- and claim-based authorization policies matching `SecurityConstants` roles and `cms_perm` claims.

## Side Effects
- Registers scoped SQL repositories, business services, FluentValidation `IValidator<T>` implementations, singletons (`IPasswordHasher`, `IJwtTokenService`, `IFileStorageService`, `IAntivirusScanner`), options configurations (`JwtOptions`, `AuthPolicyOptions`, `AttendanceOptions`, `FeeOptions`), authorization policies, and optional `EmbeddedOutboxHostedService` into `IServiceCollection`.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
