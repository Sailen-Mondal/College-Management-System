# MasterData (`CMS.Business/MasterData`)

## Overview
Implements Module 02 (Master Data, `FR-MST-01..05`) domain validation, normalization, CR #2 academic year lifecycle state transitions, grading band overlap prevention, audit logging (`MasterDataService`), and ClosedXML OpenXML `.xlsx` template generation, validated bulk import, and sanitized export (`MasterBulkImportService`).

## Interface
- `[IMasterDataService.cs:IMasterDataService]`: Public service contract exposing 23 async methods for institution profile, academic years and lifecycle transitions, semesters, departments, programs, courses, sections, regulations, grading schemes, fee heads, and holidays.
- `[MasterDataService.cs:MasterDataService]`: Sealed implementation of `IMasterDataService` taking `IMasterDataRepository` and optional `ICurrentUserContext` and `IAuditService`.
- `[IMasterBulkImportService.cs:IMasterBulkImportService]`: Public contract exposing `GenerateTemplate(string entityType)`, `ImportAsync(string entityType, Stream xlsxStream, CancellationToken cancellationToken = default)`, and `ExportAsync(string entityType, CancellationToken cancellationToken = default)`.
- `[MasterBulkImportService.cs:MasterBulkImportService]`: Sealed implementation of `IMasterBulkImportService` taking `IMasterDataRepository`, `IMasterDataService`, and `IExcelExporter`.
- Subdirectories: None.

## Invariants
- `[MasterDataService.cs:TransitionAcademicYearStateAsync]`: Enforces the CR #2 state machine (`Draft -> {Draft, AdmissionsOpen, AcademicActive}`, `AdmissionsOpen -> {AdmissionsOpen, Draft, AcademicActive}`, `AcademicActive -> {AcademicActive, Closing}`, `Closing -> {Closing, Archived}`, `Archived -> {Archived}`) and blocks archiving when `IsCurrentDefault == true`.
- `[MasterDataService.cs:UpsertGradingSchemeEntryAsync]`: Validates `0 <= MinPercent <= MaxPercent <= 100`, `0 <= GradePoint <= 10`, and rejects any percentage range overlapping existing entries in the same regulation (`InvalidOperationException`).
- `[MasterDataService.cs:MasterDataService]`: Validates required codes/names (uppercasing codes), positive IDs, date ranges (`EndDate > StartDate`), degree/course/fee-head/holiday constants, semester bounds (`1..12`), and regulation attendance/pass thresholds. Performs no RBAC checks internally (relies on API layer).
- `[MasterBulkImportService.cs:MasterBulkImportService]`: Accepts only `MasterEntityConstants.BulkImportEntities` (`departments`, `programs`, `courses`, `fee-heads`, `holidays`); requires ZIP/OOXML `PK` magic bytes (`0x50 0x4B`) on import streams; resolves `DepartmentCode`, `ProgramCode`, and `YearCode` case-insensitively; captures per-row validation errors without aborting valid rows.

## Side Effects
- Database reads/writes through `IMasterDataRepository`.
- Audit trail writes via optional `IAuditService.WriteAsync` on every `Upsert*` and `TransitionAcademicYearStateAsync` in `MasterDataService`.
- In-memory `.xlsx` parsing via `ClosedXML.Excel.XLWorkbook` and workbook generation via `IExcelExporter.Export` in `MasterBulkImportService`, plus delegated upserts through `IMasterDataService`.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
