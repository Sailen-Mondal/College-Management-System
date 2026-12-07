# CMS.Models.Library

## Overview
Defines dependency-free DTOs and static constants for Module 10 Library (`FR-LIB-01..04`), covering book catalog titles, physical copies, member-type borrowing policies, library memberships, issue/return/renewal transactions, reservations, and overdue/lost-book fines.

## Interface
- `[LibraryDtos.cs:LibraryConstants]`: Static string arrays `MemberTypes` (`Student`, `Faculty`, `Staff`), `CopyConditions` (`New`, `Good`, `Fair`, `Damaged`), `CopyStatuses` (`Available`, `Issued`, `Reserved`, `Lost`, `Damaged`, `Retired`), and `FineStatuses` (`Pending`, `Paid`, `Waived`).
- `[LibraryDtos.cs:BookCatalogDto]` and `[LibraryDtos.cs:UpsertBookRequest]`: Title catalog metadata and copy/reservation counts (defaults: `Category = "General"`, `ShelfLocation = "GEN-RACK-01"`, `ReplacementCostInr = 500.00m`).
- `[LibraryDtos.cs:BookCopyDto]` and `[LibraryDtos.cs:UpsertBookCopyRequest]`: Barcode/accession copy tracking contracts (`ConditionStatus = "Good"`, `CopyStatus = "Available"`).
- `[LibraryDtos.cs:BorrowingPolicyDto]` and `[LibraryDtos.cs:UpsertBorrowingPolicyRequest]`: Member-type loan policy defaults (`MaxBooksAllowed = 4`, `LoanDays = 14`, `MaxRenewals = 1`, `FinePerDayInr = 5.00m`).
- `[LibraryDtos.cs:LibraryMemberDto]` and `[LibraryDtos.cs:UpsertLibraryMemberRequest]`: Member registration, blocking flags, active loan counts, and pending fines.
- `[LibraryDtos.cs:BookLoanDto]`, `IssueBookRequest`, `IssueBookResultDto`, `ReturnBookRequest`, `ReturnBookResultDto`, `RenewLoanResultDto`: Circulation issue, return (including lost/damaged and reservation promotion), and renewal contracts.
- `[LibraryDtos.cs:BookReservationDto]`, `CreateReservationRequest`, `ReservationResultDto`: Title reservation queue contracts.
- `[LibraryDtos.cs:LibraryFineDto]` and `[LibraryDtos.cs:UpdateLibraryFineStatusRequest]`: Fine tracking, waiver metadata, and fee demand synchronization contracts.

## Invariants
- None (pure dependency-free POCOs and static constant arrays; no data annotations or runtime validation logic).

## Side Effects
- None.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
