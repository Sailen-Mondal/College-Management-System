# CMS.Database/sis/Tables

## Overview
Defines the relational tables for the Student Information System and Self-Service Portal (`sis`) schema, storing master student records (including APAAR/ABC ID and masked/hashed Aadhaar), semester promotions, issued certificates, parent-ward mappings, and student/parent profile update requests.

## Interface
- `[Students.sql:sis.Students]`: Master student profile table (`StudentId` PK, `EnrolmentNo` UQ, `RollNo`, `ApaarAbcId`, `UserId`, `AcademicYearId`, `ProgramId`, `SectionId`, `CurrentSemester`, `FullName`, `MaskedAadhaar`, `AadhaarHashHex`, `Status`, `SourceApplicationId`, `IsActive`; index `IX_sis_Students_Program_Sem_Sec`).
- `[StudentPromotions.sql:sis.StudentPromotions]`: Audit log of bulk promotions, detentions, and pass-outs (`PromotionId` PK, `AcademicYearId`, `StudentId`, `FromSemester`, `ToSemester`, `Decision`, `PromotedByUserId`).
- `[CertificateRequests.sql:sis.CertificateRequests]`: Student certificate issuance records (`CertificateId` PK, `StudentId`, `CertificateType`, `CertificateNo` UQ, `Purpose`, `Status`, `IssuedByUserId`, `IssuedAtUtc`).
- `[ParentStudentMap.sql:sis.ParentStudentMap]`: Parent-to-ward authorization map (`ParentMapId` PK, `ParentUserId`, `StudentId`, `Relationship`, `IsPrimary`).
- `[ProfileUpdateRequests.sql:sis.ProfileUpdateRequests]`: Self-service contact update queue (`RequestId` PK, `StudentId`, `RequestedByUserId`, `RequestedMobile`, `RequestedEmail`, `RequestedAddress`, `Reason`, `Status`, `ReviewedByUserId`).

## Invariants
- `sis.Students` enforces `UQ_sis_Students_EnrolmentNo`, FKs to `mst.AcademicYears`, `mst.Programs`, and `mst.Sections`, and `Status IN ('Active','Detained','Transferred','Dropped','PassedOut')`.
- `sis.CertificateRequests` enforces `UQ_sis_CertificateRequests_No`, FK to `sis.Students`, `CertificateType IN ('IDCard','Bonafide','Transfer','Character')`, and `Status IN ('Pending','Issued','Rejected')`.
- `sis.ParentStudentMap` enforces `UQ_sis_ParentStudentMap` on `(ParentUserId, StudentId)` and FKs to `auth.Users` and `sis.Students`.
- `sis.ProfileUpdateRequests` enforces `Status IN ('Pending','Approved','Rejected')` and FK to `sis.Students`; `sis.StudentPromotions` enforces `Decision IN ('Promoted','Detained','PassedOut')`.

## Side Effects
- Static DDL definitions creating 5 `[sis]` schema tables, constraints, defaults, and `IX_sis_Students_Program_Sem_Sec`; no runtime data mutations.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
