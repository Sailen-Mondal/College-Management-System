# CMS.Models.Reports

## Overview
Defines dependency-free DTOs and request contracts for Module 14 MIS Executive KPI Dashboards, NAAC regulatory program profiles, and Digital Personal Data Protection (DPDP) consent and erasure compliance workflows.

## Interface
- `[ReportsAndDpdpDtos.cs:ExecutiveKpiSummaryDto]`: Institution-wide KPI counts and fee totals (`ActiveStudents`, `TotalApplications`, `AdmittedApplications`, `ActiveFaculty`, `TotalFeeCollectedInr`, `TotalFeeOutstandingInr`, `ActiveLibraryLoans`, `ActiveHostelResidents`, `PublishedResultsCount`).
- `[ReportsAndDpdpDtos.cs:NaacProgramProfileDto]`: Program-level accreditation summary (`ProgramCode`, `ProgramName`, `DegreeLevel`, `DepartmentCode`, `EnrolledStudents`, `DepartmentFaculty`, `AdmissionsConverted`).
- `[ReportsAndDpdpDtos.cs:DpdpConsentRecordDto]` and `[ReportsAndDpdpDtos.cs:RecordDpdpConsentRequest]`: Consent ledger and capture contracts (`ConsentScope = "AcademicAndExamProcessing"`, `IsGranted = true`, `IsAdultSelfConsent = true`, `GuardianName`).
- `[ReportsAndDpdpDtos.cs:DpdpErasureRequestDto]` and `[ReportsAndDpdpDtos.cs:ExecuteDpdpErasureRequest]`: Data erasure tracking and execution contracts (`Status = "Completed"`, `Reason = "DPDP Act Right to Erasure Request"`).

## Invariants
- None (pure dependency-free POCOs with default property initializers; no runtime validation attributes).

## Side Effects
- None.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
