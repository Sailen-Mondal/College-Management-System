# MasterData Controllers

## Overview
REST API v1 controller and FluentValidation request validators for Module 02 Institutional Master Data, managing institution profile, academic years and lifecycle state transitions, semesters, departments, programs, courses, sections, regulations, grading schemes, fee heads, holidays, and Excel template/import/export operations.

## Interface
- `[MasterDataController.cs:MasterDataController]` - `[ApiController]`, `[Authorize]`, `[Route("api/v1/master-data")]`; constructor `MasterDataController(IMasterDataService service, IMasterBulkImportService bulkImportService, IServiceProvider serviceProvider)`.
- `[MasterDataController.cs:GetInstitutionProfile]` / `UpsertInstitutionProfile` - `GET` / `PUT institution` (`RequireAdminStaff` on PUT).
- `[MasterDataController.cs:ListAcademicYears]` / `UpsertAcademicYear` / `TransitionAcademicYearState` - `GET` / `POST academic-years`, `PATCH academic-years/{id:long}/state` (`RequireAdminStaff` on writes).
- `[MasterDataController.cs:ListSemesters]` / `UpsertSemester` - `GET academic-years/{yearId:long}/semesters`, `POST semesters` (`RequireAdminStaff` on write).
- `[MasterDataController.cs:ListDepartments]` / `UpsertDepartment` - `GET` / `POST departments` (`RequireAdminStaff` on write).
- `[MasterDataController.cs:ListPrograms]` / `UpsertProgram` - `GET` / `POST programs` (`RequireAdminStaff` on write).
- `[MasterDataController.cs:ListCourses]` / `UpsertCourse` - `GET` / `POST courses` (`RequireAdminStaff` on write).
- `[MasterDataController.cs:ListSections]` / `UpsertSection` - `GET` / `POST sections` (`RequireAdminStaff` on write).
- `[MasterDataController.cs:ListRegulations]` / `UpsertRegulation` - `GET` / `POST regulations` (`RequireAdminStaff` on write).
- `[MasterDataController.cs:ListGradingScheme]` / `UpsertGradingSchemeEntry` - `GET regulations/{regulationId:long}/grading`, `POST grading-schemes` (`RequireAdminStaff` on write).
- `[MasterDataController.cs:ListFeeHeads]` / `UpsertFeeHead` - `GET` / `POST fee-heads` (`RequireAdminStaff` on write).
- `[MasterDataController.cs:ListHolidays]` / `UpsertHoliday` - `GET` / `POST holidays` (`RequireAdminStaff` on write).
- `[MasterDataController.cs:DownloadImportTemplate]` / `BulkImport` / `ExportExcel` - `GET import/template/{entityType}`, `POST import/{entityType}`, `GET export/{entityType}` (`RequireAdminStaff` on template and import).
- `[MasterDataValidators.cs:UpsertInstitutionProfileValidator]` - `AbstractValidator<UpsertInstitutionProfileRequest>`.
- `[MasterDataValidators.cs:UpsertAcademicYearValidator]` - `AbstractValidator<UpsertAcademicYearRequest>`.
- `[MasterDataValidators.cs:UpdateAcademicYearStateValidator]` - `AbstractValidator<UpdateAcademicYearStateRequest>`.
- `[MasterDataValidators.cs:UpsertSemesterValidator]` - `AbstractValidator<UpsertSemesterRequest>`.
- `[MasterDataValidators.cs:UpsertDepartmentValidator]` - `AbstractValidator<UpsertDepartmentRequest>`.
- `[MasterDataValidators.cs:UpsertProgramValidator]` - `AbstractValidator<UpsertProgramRequest>`.
- `[MasterDataValidators.cs:UpsertCourseValidator]` - `AbstractValidator<UpsertCourseRequest>`.
- `[MasterDataValidators.cs:UpsertSectionValidator]` - `AbstractValidator<UpsertSectionRequest>`.
- `[MasterDataValidators.cs:UpsertRegulationValidator]` - `AbstractValidator<UpsertRegulationRequest>`.
- `[MasterDataValidators.cs:UpsertGradingSchemeEntryValidator]` - `AbstractValidator<UpsertGradingSchemeEntryRequest>`.
- `[MasterDataValidators.cs:UpsertFeeHeadValidator]` - `AbstractValidator<UpsertFeeHeadRequest>`.
- `[MasterDataValidators.cs:UpsertHolidayValidator]` - `AbstractValidator<UpsertHolidayRequest>`.

## Invariants
- Constructor guards `service`, `bulkImportService`, and `serviceProvider` with `ArgumentNullException.ThrowIfNull`.
- Class-level `[Authorize]` applies to all endpoints; all writes plus `DownloadImportTemplate` and `BulkImport` require `[Authorize(Policy = "RequireAdminStaff")]`.
- `ValidateAsync<T>` resolves optional `IValidator<T>` from `IServiceProvider` and runs `ValidateAndThrowAsync` before every upsert and state-transition call.
- `BulkImport` enforces non-null, non-empty `IFormFile` with `Length <= 2 * 1024 * 1024` (`MaxImportFileBytes`), throwing `ArgumentException` otherwise.
- `TransitionAcademicYearState` and `UpsertGradingSchemeEntry` catch `InvalidOperationException` and return HTTP 409 Conflict via `ApiEnvelope<T>.Fail`.
- `MasterDataValidators` enforce domain enums (`AcademicYearLifecycleStates.All`, `MasterEntityConstants.DegreeLevels`, `CourseTypes`, `FeeHeadCategories`, `HolidayTypes`), date order (`EndDate > StartDate`), `CondonationMinPercent <= MinAttendancePercent`, and `MaxPercent >= MinPercent`.
- Correlation ID resolves from `HttpContext.Items[SecurityConstants.CorrelationIdHeader]` with fallback to `HttpContext.TraceIdentifier`.

## Side Effects
- Delegates domain reads/writes to `IMasterDataService` and Excel template/import/export operations to `IMasterBulkImportService`.
- `BulkImport` opens and disposes a read stream on the uploaded `IFormFile`.
- `DownloadImportTemplate` and `ExportExcel` return `.xlsx` file downloads (`application/vnd.openxmlformats-officedocument.spreadsheetml.sheet`).

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
