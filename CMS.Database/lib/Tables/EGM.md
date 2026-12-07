# CMS.Database/lib/Tables

## Overview
Defines the 7 relational tables for the Library Management (`lib`) schema, covering bibliographic catalog titles, physical barcoded copies, library member cards, role-based borrowing policies, circulation loans, overdue/lost/damaged INR fines, and OPAC reservation holds.

## Interface
- `[Books.sql:lib.Books]`: Bibliographic book catalog (`BookId` PK, `ISBN13` UQ, `Title`, `Authors`, `Category`, `DepartmentId`, `ShelfLocation`, `ReplacementCostInr`, `IsActive`; filtered index `IX_lib_Books_Category_Title`).
- `[BookCopies.sql:lib.BookCopies]`: Physical barcoded copies (`CopyId` PK, `BookId`, `Barcode` UQ, `AccessionNo` UQ, `ConditionStatus`, `CopyStatus`, `AcquiredDate`; index `IX_lib_BookCopies_Book_Status`).
- `[LibraryMembers.sql:lib.LibraryMembers]`: Library member registry (`MemberId` PK, `MemberCode` UQ, `MemberType`, `StudentId`, `FacultyId`, `UserId`, `FullName`, `IsBlocked`, `IsActive`; index `IX_lib_LibraryMembers_Student_Faculty`).
- `[BorrowingPolicies.sql:lib.BorrowingPolicies]`: Role-based borrowing rules (`PolicyId` PK, `MemberType` UQ, `MaxBooksAllowed`, `LoanDays`, `MaxRenewals`, `FinePerDayInr`, `GraceDays`, `IsActive`).
- `[BookLoans.sql:lib.BookLoans]`: Circulation loan records (`LoanId` PK, `CopyId`, `BookId`, `MemberId`, `IssuedAtUtc`, `DueDateUtc`, `ReturnedAtUtc`, `RenewalCount`, `LoanStatus`; index `IX_lib_BookLoans_Member_Status`).
- `[LibraryFines.sql:lib.LibraryFines]`: Library fine ledger and fee sync status (`FineId` PK, `LoanId`, `MemberId`, `FineType`, `FineAmountInr`, `FineStatus`, `FeeDemandId`, `FeeSyncStatus`; index `IX_lib_LibraryFines_Member_Status`).
- `[BookReservations.sql:lib.BookReservations]`: OPAC reservation queue (`ReservationId` PK, `BookId`, `MemberId`, `ReservedAtUtc`, `ReadyAtUtc`, `ExpiresAtUtc`, `Status`; index `IX_lib_BookReservations_Book_Status`).

## Invariants
- Enforces unique constraints on `Books(ISBN13)`, `BookCopies(Barcode)`, `BookCopies(AccessionNo)`, `LibraryMembers(MemberCode)`, and `BorrowingPolicies(MemberType)`.
- Enforces CHECK constraints for `ConditionStatus`, `CopyStatus` (`Available`, `Issued`, `Reserved`, `Lost`, `Damaged`, `Retired`), `MemberType` (`Student`, `Faculty`, `Staff`), `LoanStatus` (`Active`, `Returned`, `Lost`), `FineType`/`FineStatus`/`FeeSyncStatus`, and `BookReservations.Status`.
- Foreign keys link intra-schema tables and `mst.Departments`, `fac.FacultyProfiles`, and `auth.Users`; `StudentId` on `LibraryMembers` is a soft link.

## Side Effects
- Static DDL definitions creating 7 `[lib]` schema tables, constraints, defaults, and indexes; no runtime data mutations.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
