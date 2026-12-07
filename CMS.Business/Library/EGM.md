# Library (`CMS.Business/Library`)

## Overview
Implements Module 10 (Library, `FR-LIB-01..04`) business services covering book catalogue search and Excel export, physical copy management, borrowing policy configuration, member registration, book issue/return/renewal workflows, reservation queues with promotion alerts, and library fine synchronization with student fee demands.

## Interface
- `[ILibraryService.cs:ILibraryService]`: Public service contract (`SearchCatalogueAsync`, `UpsertBookAsync`, `ListCopiesAsync`, `UpsertCopyAsync`, `ListPoliciesAsync`, `UpsertPolicyAsync`, `ListMembersAsync`, `UpsertMemberAsync`, `ListLoansAsync`, `IssueLoanAsync`, `ReturnLoanAsync`, `RenewLoanAsync`, `ListReservationsAsync`, `CreateReservationAsync`, `CancelReservationAsync`, `ListFinesAsync`, `UpdateFineStatusAsync`, `ExportCatalogueExcelAsync`).
- `[LibraryService.cs:LibraryService]`: Sealed implementation of `ILibraryService` taking `ILibraryRepository`, `IExcelExporter`, and optional `ICurrentUserContext`, `IAuditService`, `INotificationDispatcher`, and `IFeeDemandIssuer`.
- Subdirectories: None.

## Invariants
- `[LibraryService.cs:LibraryService]`: Throws `ArgumentNullException` if `repository` or `excelExporter` is null.
- `[LibraryService.cs:EnsureLibraryManager]`: When authenticated, requires `LIBRARIAN`, `SUPER_ADMIN`, `PRINCIPAL`, or `REGISTRAR` for catalogue/copy/policy/member/issue/return/fine-status mutations and non-scoped reads.
- `[LibraryService.cs:IsStudentOrWardScope]` / `[LibraryService.cs:IsFacultySelfScope]`: Restricts `STUDENT` to own `StudentId`, `PARENT` to `WardStudentIds`, and `FACULTY` to own `FacultyId`/`MemberId` for member, loan, renewal, reservation, and (for student/parent) fine operations.
- Domain validation: `UpsertCopyAsync` validates `CopyConditions` and `CopyStatuses`; `UpsertPolicyAsync` validates `MemberTypes`; `IssueLoanAsync` requires `CopyId` or non-whitespace `Barcode`; `UpdateFineStatusAsync` validates and normalizes `FineStatuses` (`Pending`, `Paid`, `Waived`).
- `[LibraryService.cs:ThrowIfDomainError]`: Maps repository `ResultCode == -1` to `KeyNotFoundException` and other non-zero codes to `InvalidOperationException`; `CancelReservationAsync` and `UpdateFineStatusAsync` throw `KeyNotFoundException` if zero rows are affected.

## Side Effects
- Database reads/writes through `ILibraryRepository`.
- Cross-module fee demand creation via optional `IFeeDemandIssuer.CreateDemandFromServiceAsync` (`"LIB-FINE"`, 7-day due date) and fine sync update in `ReturnLoanAsync` when a fine is assessed on a student loan.
- Outbox notification enqueueing via optional `INotificationDispatcher.EnqueueAsync` (`JobType = "LIB_RESERVATION_READY"`, `Channel = "EMAIL"` or `"SMS"`) when a return promotes a queued reservation.
- In-memory Excel export via `IExcelExporter.Export` in `ExportCatalogueExcelAsync`.
- Audit trail writes via optional `IAuditService.WriteAsync` on book, copy, policy, member, loan, reservation, and fine mutations.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
