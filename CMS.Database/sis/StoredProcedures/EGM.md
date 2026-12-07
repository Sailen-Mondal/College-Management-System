# CMS.Database/sis/StoredProcedures

## Overview
Implements 13 stored procedures in the `sis` schema covering student CRUD/search, idempotent admission-to-student conversion, bulk semester promotion, certificate issuance, parent-ward linking, and portal profile update workflows.

## Interface
- `[usp_SIS_Student_GetById.sql:sis.usp_SIS_Student_GetById]`, `[usp_SIS_Student_List.sql:sis.usp_SIS_Student_List]`, `[usp_SIS_Student_Upsert.sql:sis.usp_SIS_Student_Upsert]`, `[usp_SIS_Student_UpdateStatus.sql:sis.usp_SIS_Student_UpdateStatus]`: Student lookup (omitting `AadhaarHashHex` and `AddressLine` in GetById), filtered listing, upsert, and status updates.
- `[usp_SIS_Student_CreateFromAdmission.sql:sis.usp_SIS_Student_CreateFromAdmission]`: Idempotently enrols an admitted application by `SourceApplicationId`, generating a unique `EnrolmentNo` (`VITM26` prefix) and returning `StudentId`, `EnrolmentNo`, `CreatedNew`.
- `[usp_SIS_Student_BulkPromote.sql:sis.usp_SIS_Student_BulkPromote]`: Bulk promotes/detains/passes-out active students and records `sis.StudentPromotions`.
- `[usp_SIS_Certificate_Issue.sql:sis.usp_SIS_Certificate_Issue]` and `[usp_SIS_Certificate_List.sql:sis.usp_SIS_Certificate_List]`: Generates `CERT-...` numbers, issues certificates, and lists certificate records.
- `[usp_SIS_ParentWard_Link.sql:sis.usp_SIS_ParentWard_Link]` and `[usp_SIS_ParentWard_List.sql:sis.usp_SIS_ParentWard_List]`: MERGE-links parent users to wards and lists linked wards.
- `[usp_POR_ProfileRequest_Create.sql:sis.usp_POR_ProfileRequest_Create]`, `[usp_POR_ProfileRequest_List.sql:sis.usp_POR_ProfileRequest_List]`, `[usp_POR_ProfileRequest_Review.sql:sis.usp_POR_ProfileRequest_Review]`: Creates, lists, and reviews portal profile update requests, applying non-blank contact updates to `sis.Students` on approval.

## Invariants
- All 13 procedures enforce `SET NOCOUNT ON`; all 9 mutating procedures enforce `SET XACT_ABORT ON`.
- `usp_SIS_Student_CreateFromAdmission`, `usp_SIS_Student_BulkPromote`, and `usp_POR_ProfileRequest_Review` execute inside `BEGIN TRAN` with `WITH (UPDLOCK, HOLDLOCK)`.
- `usp_SIS_Student_CreateFromAdmission` returns `CreatedNew = 0` if `SourceApplicationId` is already enrolled and falls back to the first active section if `@SectionId` is `NULL`.
- `usp_SIS_Student_BulkPromote` only modifies `Status = 'Active'` rows and advances `CurrentSemester` only when `@Decision = 'Promoted'`.
- `usp_POR_ProfileRequest_Review` only processes `Status = 'Pending'` requests and preserves existing `Mobile`/`Email`/`AddressLine` when requested fields are blank.

## Side Effects
- Mutates `sis.Students`, `sis.StudentPromotions`, `sis.CertificateRequests`, `sis.ParentStudentMap`, and `sis.ProfileUpdateRequests` in write procedures.
- Read-only SELECT only: `usp_POR_ProfileRequest_List`, `usp_SIS_Certificate_List`, `usp_SIS_ParentWard_List`, `usp_SIS_Student_GetById`, `usp_SIS_Student_List`.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
