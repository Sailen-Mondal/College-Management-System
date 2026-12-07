# CMS.Models.Admissions

## Overview
Dependency-free data transfer objects and static domain constants for Module 03 Admissions (`FR-ADM-01..08`), covering admission cycles, applicant submissions, payment recording, scrutiny stage transitions, merit generation, and admission analytics.

## Interface
- `[AdmissionDtos.cs:AdmissionsConstants]`: Static domain arrays `Categories` (`General`, `OBC-NCL`, `SC`, `ST`, `EWS`), `ScrutinyStages` (`Submitted`, `Verified`, `Shortlisted`, `Admitted`, `Rejected`, `Withdrawn`), and `DocumentTypes` (`Photo`, `Marksheet12th`, `IdProof`, `CategoryCert`).
- `[AdmissionDtos.cs:AdmissionCycleDto]`: Read contract for an admission cycle (`CycleId`, `AcademicYearId`, `YearCode`, `ProgramId`, `ProgramCode`, `ProgramName`, `CycleCode`, `Title`, `OpenDate`, `CloseDate`, `ApplicationFeeInr`, `TotalIntake`, seat counts by category, `IsActive`).
- `[AdmissionDtos.cs:UpsertAdmissionCycleRequest]`: Write contract for creating or updating an admission cycle (defaults: `ApplicationFeeInr = 500.00m`, `TotalIntake = 60`, `GeneralSeats = 30`, `ObcNclSeats = 16`, `ScSeats = 9`, `StSeats = 5`, `IsActive = true`).
- `[AdmissionDtos.cs:AdmissionApplicationDto]`: Read contract for an admission application including applicant details, academic scores (`TwelfthPercent`, `EntranceScore`, `MeritIndexScore`), payment status, scrutiny status, merit allocation (`AllocatedCategory`, `MeritRank`), and enrolment linkage (`EnrolledStudentId`, `EnrolmentNo`).
- `[AdmissionDtos.cs:SubmitApplicationRequest]`: Request contract for submitting an admission application (defaults: `DateOfBirth = 2008-01-01`, `Gender = "Male"`, `Category = "General"`).
- `[AdmissionDtos.cs:SubmitApplicationResultDto]`: Result contract returning `ResultCode`, `ResultMessage`, `ApplicationId`, and `ApplicationNo`.
- `[AdmissionDtos.cs:RecordApplicationPaymentRequest]`: Request contract carrying `PaymentReference`.
- `[AdmissionDtos.cs:TransitionScrutinyStageRequest]`: Request contract for advancing scrutiny status (`ToStatus` defaulting to `"Verified"`, optional `Remarks`).
- `[AdmissionDtos.cs:MeritGenerationResultDto]`: Summary contract returning `CycleId`, `EvaluatedCount`, and `ShortlistedCount`.
- `[AdmissionDtos.cs:AdmissionAnalyticsItemDto]`: Category-level funnel counts (`TotalApplications`, `PaidCount`, `VerifiedCount`, `ShortlistedCount`, `AdmittedCount`, `RejectedCount`).

## Invariants
- None (pure dependency-free POCOs and static constant arrays; `CMS.Models` targets `netstandard2.0` with zero NuGet packages and no `DateOnly`/`TimeOnly`).

## Side Effects
- None.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
