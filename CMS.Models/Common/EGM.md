# CMS.Models.Common

## Overview
Contains cross-cutting shared contracts and security constants used across all modules: standard API response envelopes, RFC 7807 problem details, pagination primitives, cross-module integration DTOs (`adm -> sis`, `exam -> fee`, `lib/ht -> fee`), and RBAC role constants.

## Interface
- `[ApiEnvelope.cs:ApiEnvelope<T>]`: Standard response wrapper (`Success`, `Data`, `Error`, `CorrelationId`, `TimestampUtc`) with factory methods `Ok(T data, string? correlationId = null)`, `Fail(ProblemDetailsDto error, string? correlationId = null)`, and `Fail(string title, int status, string? detail = null, string? correlationId = null, string? instance = null)`.
- `[ProblemDetailsDto.cs:ProblemDetailsDto]`: RFC 7807 error payload (`Type`, `Title`, `Status`, `Detail`, `Instance`, `Errors`).
- `[PagedModels.cs:PagedRequest]`: Pagination input (`PageNumber = 1`, `PageSize = 25`, `SearchTerm`, `SortBy`, `SortDescending`) and `Normalize(int maxPageSize = 200)`.
- `[PagedModels.cs:PagedResult<T>]`: Paginated output (`Items`, `TotalCount`, `PageNumber`, `PageSize`, computed `TotalPages`, `HasPreviousPage`, `HasNextPage`).
- `[CrossModuleContractDtos.cs:StudentEnrolmentContractRequest]` and `[CrossModuleContractDtos.cs:StudentEnrolmentContractResult]`: Admission-to-SIS student enrolment handoff contracts.
- `[CrossModuleContractDtos.cs:FeeDuesEligibilityResult]`: Fee clearance verification contract (`IsCleared`, `OutstandingAmountInr`, `HasUnclearedCheque`, `Reason`).
- `[CrossModuleContractDtos.cs:ServiceFeeDemandRequest]` and `[CrossModuleContractDtos.cs:ServiceFeeDemandResult]`: Cross-module service fee demand creation contract (`SourceModule`, `SourceRecordId`, `FeeHeadCode`, `AmountInr`, `DueDate`).
- `[SecurityConstants.cs:SecurityConstants]` and `[SecurityConstants.cs:SecurityConstants.Roles]`: Shared header/claim/client constants (`CorrelationIdHeader = "X-Correlation-ID"`, `OwinSessionIdClaim = "cms_sid"`, `ApiClientName = "CmsApiClient"`) and all 11 RBAC role codes (`SUPER_ADMIN`, `PRINCIPAL`, `REGISTRAR`, `HOD`, `FACULTY`, `EXAM_CONTROLLER`, `ACCOUNTANT`, `LIBRARIAN`, `WARDEN`, `STUDENT`, `PARENT`) plus `Roles.All`.

## Invariants
- `[ApiEnvelope.cs:ApiEnvelope<T>.Fail]`: throws `ArgumentNullException` when `error` is null; overload taking `title` and `status` sets `Type` to `$"https://httpstatuses.com/{status}"`.
- `[PagedModels.cs:PagedRequest.Normalize]`: clamps `PageNumber < 1` to `1`, `PageSize < 1` to `25`, and `PageSize > maxPageSize` to `maxPageSize`.
- `[PagedModels.cs:PagedResult<T>]`: `TotalPages` evaluates to `0` when `PageSize <= 0`, otherwise `(int)Math.Ceiling(TotalCount / (double)PageSize)`; `HasPreviousPage` is `PageNumber > 1`; `HasNextPage` is `PageNumber < TotalPages`.
- `[ProblemDetailsDto.cs:ProblemDetailsDto.Errors]`: setter normalizes null to an empty `Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)` and copies non-null dictionaries with `StringComparer.OrdinalIgnoreCase`.

## Side Effects
- None.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
