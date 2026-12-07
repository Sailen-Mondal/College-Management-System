# CMS.Models.Students

## Overview
Defines dependency-free DTOs, request models, and static constants for Module 04 Student Information System (`SIS`), covering student profiles, bulk semester promotion, lifecycle status updates, certificate issuance, parent-ward linkage, and a 360-degree student summary DTO.

## Interface
- `[StudentDtos.cs:StudentConstants]`: Static string arrays `LifecycleStatuses` (`Active`, `Detained`, `Transferred`, `Dropped`, `PassedOut`), `PromotionDecisions` (`Promoted`, `Detained`, `PassedOut`), and `CertificateTypes` (`IDCard`, `Bonafide`, `Transfer`, `Character`).
- `[StudentDtos.cs:StudentProfileDto]` and `[StudentDtos.cs:UpsertStudentRequest]`: Student profile read and upsert contracts (including `ApaarAbcId`, `MaskedAadhaar` / `AadhaarNumber`, `SourceApplicationId`, and Indian defaults).
- `[StudentDtos.cs:BulkPromoteStudentsRequest]` and `[StudentDtos.cs:UpdateStudentStatusRequest]`: Batch semester promotion and lifecycle status transition contracts.
- `[StudentDtos.cs:CertificateRecordDto]` and `[StudentDtos.cs:IssueCertificateRequest]`: Student certificate issuance contracts (`CertificateType = "Bonafide"`, `Status = "Issued"`).
- `[StudentDtos.cs:ParentWardDto]` and `[StudentDtos.cs:LinkParentWardRequest]`: Parent user to student ward linkage contracts (`Relationship = "Guardian"`, `IsPrimary = true`).
- `[StudentDtos.cs:Student360Dto]`: Aggregated student profile view combining `Student`, `AttendanceSummary`, `FeeEligibility`, `LibraryLoans`, `LibraryFines`, `HostelAllocations`, `TransportAllocations`, and `Certificates`.

## Invariants
- None (pure dependency-free POCOs and static constant arrays; composes sibling DTOs from `CMS.Models.Attendance`, `CMS.Models.Common`, `CMS.Models.HostelTransport`, and `CMS.Models.Library`).

## Side Effects
- None.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
