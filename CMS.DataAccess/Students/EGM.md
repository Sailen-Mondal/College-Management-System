# CMS.DataAccess/Students

## Overview
Provides the ADO.NET repository contract and SQL Server stored-procedure implementation for Module 04 Student Information System (`sis` schema), covering student profiles, admission-to-SIS enrolment creation, bulk promotion, status updates, certificates, and parent-ward links.

## Interface
- `[IStudentRepository.cs:IStudentRepository]` - Repository contract exposing `ListStudentsAsync`, `GetStudentByIdAsync`, `UpsertStudentAsync`, `CreateFromAdmissionAsync`, `BulkPromoteAsync`, `UpdateStatusAsync`, `ListCertificatesAsync`, `IssueCertificateAsync`, `ListParentWardsAsync`, and `LinkParentWardAsync`.
- `[SqlStudentRepository.cs:SqlStudentRepository]` - Sealed implementation executing `[sis].[usp_SIS_Student_List]`, `[sis].[usp_SIS_Student_GetById]`, `[sis].[usp_SIS_Student_Upsert]`, `[sis].[usp_SIS_Student_CreateFromAdmission]`, `[sis].[usp_SIS_Student_BulkPromote]`, `[sis].[usp_SIS_Student_UpdateStatus]`, `[sis].[usp_SIS_Certificate_List]`, `[sis].[usp_SIS_Certificate_Issue]`, `[sis].[usp_SIS_ParentWard_List]`, and `[sis].[usp_SIS_ParentWard_Link]` via `ISqlHelper`.

## Invariants
- `SqlStudentRepository` requires a non-null `ISqlHelper` instance at construction.
- `UpsertStudentAsync`, `CreateFromAdmissionAsync`, `BulkPromoteAsync`, and `LinkParentWardAsync` guard against null request DTOs via `ArgumentNullException.ThrowIfNull`.
- `UpsertStudentAsync` accepts only pre-masked Aadhaar (`maskedAadhaar`) and SHA-256 hash (`aadhaarHashHex`), never plaintext Aadhaar values.
- Date parameters (`DateOfBirth`) are normalized via `.Date` with `SqlDbType.Date`.
- `CreateFromAdmissionAsync` returns an empty `StudentEnrolmentContractResult` if the stored procedure returns no row.

## Side Effects
- Reads and mutates student records, enrolment numbers, semester promotions, issued certificates, and parent-ward mappings in the `[sis]` SQL schema.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
