# CMS.Database/lib/StoredProcedures

## Overview
Implements 17 stored procedures in the `lib` schema covering OPAC book/copy catalog CRUD and search, member and borrowing policy management, atomic loan issue/renew/return with fine assessment and reservation hold promotion, and reservation lifecycle management.

## Interface
- `[usp_LIB_Book_List.sql:lib.usp_LIB_Book_List]`, `[usp_LIB_Book_Upsert.sql:lib.usp_LIB_Book_Upsert]`, `[usp_LIB_Copy_List.sql:lib.usp_LIB_Copy_List]`, `[usp_LIB_Copy_Upsert.sql:lib.usp_LIB_Copy_Upsert]`: Catalog search with copy availability counts and natural-key book/copy upserts.
- `[usp_LIB_Member_List.sql:lib.usp_LIB_Member_List]`, `[usp_LIB_Member_Upsert.sql:lib.usp_LIB_Member_Upsert]`, `[usp_LIB_Policy_List.sql:lib.usp_LIB_Policy_List]`, `[usp_LIB_Policy_Upsert.sql:lib.usp_LIB_Policy_Upsert]`: Member listing/upsert and policy listing/MERGE upsert.
- `[usp_LIB_Loan_Issue.sql:lib.usp_LIB_Loan_Issue]`, `[usp_LIB_Loan_List.sql:lib.usp_LIB_Loan_List]`, `[usp_LIB_Loan_Renew.sql:lib.usp_LIB_Loan_Renew]`, `[usp_LIB_Loan_Return.sql:lib.usp_LIB_Loan_Return]`: Atomic circulation issue, listing, policy-bounded renewal, and return/lost processing with fine creation and hold promotion.
- `[usp_LIB_Fine_List.sql:lib.usp_LIB_Fine_List]`, `[usp_LIB_Fine_UpdateStatus.sql:lib.usp_LIB_Fine_UpdateStatus]`: Fine listing and status/fee-sync updates.
- `[usp_LIB_Reservation_Create.sql:lib.usp_LIB_Reservation_Create]`, `[usp_LIB_Reservation_List.sql:lib.usp_LIB_Reservation_List]`, `[usp_LIB_Reservation_Cancel.sql:lib.usp_LIB_Reservation_Cancel]`: OPAC hold queue creation, listing, and cancellation.

## Invariants
- All 17 procedures enforce `SET NOCOUNT ON`; all mutating procedures enforce `SET XACT_ABORT ON`.
- `usp_LIB_Loan_Issue`, `usp_LIB_Loan_Renew`, `usp_LIB_Loan_Return`, `usp_LIB_Reservation_Create`, and `usp_LIB_Reservation_Cancel` execute in `BEGIN TRAN` with `UPDLOCK, HOLDLOCK`.
- `usp_LIB_Loan_Issue` enforces active/unblocked member, available/own-reserved copy, and policy `MaxBooksAllowed` (`ResultCode` `0`, `-1..-5`).
- `usp_LIB_Loan_Renew` enforces `MaxRenewals` (`-6`) and blocks renewal if another member holds an active reservation (`-5`).
- `usp_LIB_Loan_Return` assesses `LostBook` (`ReplacementCostInr`) or `Overdue` fines (after `GraceDays`), promotes the next `Pending` hold to `ReadyForPickup` (48-hour expiry), and updates `CopyStatus`.
- `usp_LIB_Reservation_Cancel` releases a `Reserved` copy to `Available` only when cancelling a `ReadyForPickup` hold with no other `ReadyForPickup` holds remaining.

## Side Effects
- Mutates `lib.Books`, `lib.BookCopies`, `lib.LibraryMembers`, `lib.BorrowingPolicies`, `lib.BookLoans`, `lib.LibraryFines`, and `lib.BookReservations` in write procedures.
- Read-only SELECT only: `usp_LIB_Book_List`, `usp_LIB_Copy_List`, `usp_LIB_Fine_List`, `usp_LIB_Loan_List`, `usp_LIB_Member_List`, `usp_LIB_Policy_List`, `usp_LIB_Reservation_List`.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
