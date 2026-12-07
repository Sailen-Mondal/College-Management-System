# CMS.DataAccess/Library

## Overview
Provides the ADO.NET repository contract and SQL Server stored-procedure implementation for Module 10 Library Management (`lib` schema), covering book catalog, physical copies, borrowing policies, library members, loans (issue/return/renew), reservations, and fines.

## Interface
- `[ILibraryRepository.cs:ILibraryRepository]` - Repository contract exposing `ListBooksAsync`, `UpsertBookAsync`, `ListCopiesAsync`, `UpsertCopyAsync`, `ListPoliciesAsync`, `UpsertPolicyAsync`, `ListMembersAsync`, `UpsertMemberAsync`, `ListLoansAsync`, `IssueLoanAsync`, `ReturnLoanAsync`, `RenewLoanAsync`, `ListReservationsAsync`, `CreateReservationAsync`, `CancelReservationAsync`, `ListFinesAsync`, and `UpdateFineStatusAsync`.
- `[SqlLibraryRepository.cs:SqlLibraryRepository]` - Sealed implementation executing `[lib].[usp_LIB_Book_List]`, `[lib].[usp_LIB_Book_Upsert]`, `[lib].[usp_LIB_Copy_List]`, `[lib].[usp_LIB_Copy_Upsert]`, `[lib].[usp_LIB_Policy_List]`, `[lib].[usp_LIB_Policy_Upsert]`, `[lib].[usp_LIB_Member_List]`, `[lib].[usp_LIB_Member_Upsert]`, `[lib].[usp_LIB_Loan_List]`, `[lib].[usp_LIB_Loan_Issue]`, `[lib].[usp_LIB_Loan_Return]`, `[lib].[usp_LIB_Loan_Renew]`, `[lib].[usp_LIB_Reservation_List]`, `[lib].[usp_LIB_Reservation_Create]`, `[lib].[usp_LIB_Reservation_Cancel]`, `[lib].[usp_LIB_Fine_List]`, and `[lib].[usp_LIB_Fine_UpdateStatus]` via `ISqlHelper`.

## Invariants
- `SqlLibraryRepository` requires a non-null `ISqlHelper` instance at construction.
- Write operations reject null request objects via `ArgumentNullException.ThrowIfNull`.
- Circulation and reservation procedures (`IssueLoanAsync`, `ReturnLoanAsync`, `RenewLoanAsync`, `CreateReservationAsync`) return `ResultCode = -1` if the SP returns no row.
- `AcquiredDate` is truncated via `.Date` and bound as `SqlDbType.Date`.

## Side Effects
- Reads and mutates book catalog records, copy availability statuses, member block states, loan records, reservation queues, and library fines in the `[lib]` SQL schema.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
