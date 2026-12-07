# Portal Controllers

## Overview
REST API v1 controller for Module 13 Student and Parent Portal, exposing aggregated student/ward dashboards and student profile update request listing, submission, and administrative review.

## Interface
- `[PortalController.cs:PortalController]` - `[ApiController]`, `[Authorize]`, `[Route("api/v1/portal")]`; constructor `PortalController(IPortalService service)`.
- `[PortalController.cs:GetDashboard]` - `[HttpGet("dashboard")]`; returns portal dashboard for an optional `studentId`.
- `[PortalController.cs:ListProfileRequests]` - `[HttpGet("profile-requests")]`; lists student profile update requests filtered by `studentId` and `status`.
- `[PortalController.cs:SubmitProfileRequest]` - `[HttpPost("profile-requests")]`; submits a student profile update request.
- `[PortalController.cs:ReviewProfileRequest]` - `[HttpPost("profile-requests/{requestId:long}/review")]`; reviews and approves/rejects a profile update request.

## Invariants
- Constructor guards `service` with `ArgumentNullException.ThrowIfNull`.
- Class-level `[Authorize]` applies to all endpoints (no endpoint-level policy attributes or FluentValidation calls exist in `PortalController`).
- `ReviewProfileRequest` catches `InvalidOperationException` and returns HTTP 409 Conflict (`"Profile Review Conflict"`) via `ApiEnvelope<int>.Fail`.
- Correlation ID resolves from `HttpContext.Items[SecurityConstants.CorrelationIdHeader]` with fallback to `HttpContext.TraceIdentifier`.

## Side Effects
- Delegates dashboard queries and profile update request workflows to `IPortalService` (`GetDashboardAsync`, `ListProfileRequestsAsync`, `SubmitProfileRequestAsync`, `ReviewProfileRequestAsync`).

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
