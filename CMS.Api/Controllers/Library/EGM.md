# Library Controllers

## Overview
REST API v1 controller and FluentValidation request validators for Module 10 Library Management, exposing book catalogue search and Excel export, physical copies, borrowing policies, library members, loans (issue, return, renew), reservations, and fines.

## Interface
- `[LibraryController.cs:LibraryController]` - `[ApiController]`, `[Authorize]`, `[Route("api/v1/library")]`; constructor `LibraryController(ILibraryService service, IServiceProvider serviceProvider)`.
- `[LibraryController.cs:ListBooks]` - `[HttpGet("books")]`; searches the book catalogue (`activeOnly = true`).
- `[LibraryController.cs:UpsertBook]` - `[HttpPost("books")]`; creates or updates a book record.
- `[LibraryController.cs:ExportCatalogue]` - `[HttpGet("books/export")]`; exports book catalogue as `.xlsx`.
- `[LibraryController.cs:ListCopies]` - `[HttpGet("copies")]`; lists book copies.
- `[LibraryController.cs:UpsertCopy]` - `[HttpPost("copies")]`; creates or updates a physical copy.
- `[LibraryController.cs:ListPolicies]` - `[HttpGet("policies")]`; lists borrowing policies.
- `[LibraryController.cs:UpsertPolicy]` - `[HttpPost("policies")]`; creates or updates a borrowing policy.
- `[LibraryController.cs:ListMembers]` - `[HttpGet("members")]`; lists library members.
- `[LibraryController.cs:UpsertMember]` - `[HttpPost("members")]`; creates or updates a library member.
- `[LibraryController.cs:ListLoans]` - `[HttpGet("loans")]`; lists book loans (`overdueOnly = false`).
- `[LibraryController.cs:IssueLoan]` - `[HttpPost("loans/issue")]`; issues a book copy to a member.
- `[LibraryController.cs:ReturnLoan]` - `[HttpPost("loans/{loanId:long}/return")]`; returns an issued book.
- `[LibraryController.cs:RenewLoan]` - `[HttpPost("loans/{loanId:long}/renew")]`; renews an active loan.
- `[LibraryController.cs:ListReservations]` - `[HttpGet("reservations")]`; lists book reservations.
- `[LibraryController.cs:CreateReservation]` - `[HttpPost("reservations")]`; creates a book reservation.
- `[LibraryController.cs:CancelReservation]` - `[HttpPost("reservations/{reservationId:long}/cancel")]`; cancels a reservation.
- `[LibraryController.cs:ListFines]` - `[HttpGet("fines")]`; lists library fines.
- `[LibraryController.cs:UpdateFineStatus]` - `[HttpPost("fines/{fineId:long}/status")]`; updates fine payment/waiver status.
- `[LibraryValidators.cs:UpsertBookValidator]` - `AbstractValidator<UpsertBookRequest>`.
- `[LibraryValidators.cs:UpsertBookCopyValidator]` - `AbstractValidator<UpsertBookCopyRequest>`.
- `[LibraryValidators.cs:UpsertBorrowingPolicyValidator]` - `AbstractValidator<UpsertBorrowingPolicyRequest>`.
- `[LibraryValidators.cs:UpsertLibraryMemberValidator]` - `AbstractValidator<UpsertLibraryMemberRequest>`.
- `[LibraryValidators.cs:IssueBookValidator]` - `AbstractValidator<IssueBookRequest>`.
- `[LibraryValidators.cs:CreateReservationValidator]` - `AbstractValidator<CreateReservationRequest>`.

## Invariants
- Constructor guards `service` and `serviceProvider` with `ArgumentNullException.ThrowIfNull`.
- Class-level `[Authorize]` applies to all endpoints (no endpoint-level role or policy attributes).
- `ValidateAsync<T>` resolves optional `IValidator<T>` from `IServiceProvider` and runs `ValidateAndThrowAsync` on `UpsertBook`, `UpsertCopy`, `UpsertPolicy`, `UpsertMember`, `IssueLoan`, and `CreateReservation` (`ReturnLoan` and `UpdateFineStatus` do not invoke `ValidateAsync`).
- `IssueLoan`, `ReturnLoan`, `RenewLoan`, and `CreateReservation` catch `InvalidOperationException` and return HTTP 409 Conflict via `ApiEnvelope<T>.Fail`.
- `LibraryValidators` enforce `LibraryConstants.MemberTypes`, `ReplacementCostInr > 0`, `MaxBooksAllowed` (1..50), `LoanDays` (1..365), `MaxRenewals` (0..10), `GraceDays` (0..30), and require either `CopyId` or non-blank `Barcode` on `IssueBookRequest`.
- Correlation ID resolves from `HttpContext.Items[SecurityConstants.CorrelationIdHeader]` with fallback to `HttpContext.TraceIdentifier`.

## Side Effects
- Delegates all catalogue, copy, policy, member, loan, reservation, and fine operations to `ILibraryService`.
- `ExportCatalogue` returns an Excel file response (`application/vnd.openxmlformats-officedocument.spreadsheetml.sheet`, `cms-library-catalogue.xlsx`).
- Resolves `IValidator<T>` instances from `IServiceProvider`.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
