# Exams Controllers

## Overview
REST API v1 controller and FluentValidation request validators for Module 08 Examinations and Results, covering exam types and cycles, clash-checked date sheets, hall ticket evaluation and PDF export, marks entry/Excel import/lock/moderation, result processing and publishing, grade card PDF export, and cycle analytics.

## Interface
- `[ExamsController.cs:ExamsController]` - `[ApiController]`, `[Authorize]`, `[Route("api/v1/exams")]`; constructor `ExamsController(IExamService service, IServiceProvider serviceProvider)`.
- `[ExamsController.cs:ListTypes]` - `[HttpGet("types")]`; lists exam types.
- `[ExamsController.cs:ListCycles]` - `[HttpGet("cycles")]`; lists exam cycles.
- `[ExamsController.cs:ListDateSheet]` - `[HttpGet("datesheets")]`; lists date sheet entries.
- `[ExamsController.cs:UpsertDateSheet]` - `[HttpPost("datesheets")]`; creates or updates a clash-checked date sheet slot.
- `[ExamsController.cs:ListHallTickets]` - `[HttpGet("hall-tickets")]`; lists hall tickets.
- `[ExamsController.cs:EvaluateHallTicket]` - `[HttpPost("hall-tickets/evaluate")]`; evaluates eligibility and issues hall ticket.
- `[ExamsController.cs:DownloadHallTicketPdf]` - `[HttpGet("hall-tickets/{examCycleId:long}/{studentId:long}/pdf")]`; renders hall ticket PDF.
- `[ExamsController.cs:ListMarks]` - `[HttpGet("marks")]`; lists student exam marks.
- `[ExamsController.cs:SaveMark]` - `[HttpPost("marks")]`; saves a student exam mark.
- `[ExamsController.cs:ImportMarksExcel]` - `[HttpPost("marks/import-excel")]`; imports marks from an uploaded `.xlsx` file.
- `[ExamsController.cs:LockMarks]` - `[HttpPost("marks/lock")]`; locks marks for a cycle/course.
- `[ExamsController.cs:ModerateMark]` - `[HttpPost("marks/{markId:long}/moderate")]`; applies mark moderation.
- `[ExamsController.cs:ProcessResults]` - `[HttpPost("cycles/{examCycleId:long}/process-results")]`; processes results for an exam cycle.
- `[ExamsController.cs:PublishResults]` - `[HttpPost("cycles/{examCycleId:long}/publish-results")]`; publishes processed results for an exam cycle.
- `[ExamsController.cs:ListResults]` - `[HttpGet("results")]`; lists published or processed results.
- `[ExamsController.cs:DownloadGradeCardPdf]` - `[HttpGet("results/{examCycleId:long}/{studentId:long}/pdf")]`; renders grade card PDF.
- `[ExamsController.cs:GetAnalytics]` - `[HttpGet("cycles/{examCycleId:long}/analytics")]`; returns exam cycle analytics.
- `[ExamsValidators.cs:UpsertDateSheetValidator]` - `AbstractValidator<UpsertExamDateSheetRequest>` enforcing `ExamCycleId > 0`, `ExamTypeId > 0`, `CourseId > 0`, and `SessionSlot` in `ExamConstants.SessionSlots`.
- `[ExamsValidators.cs:SaveExamMarkValidator]` - `AbstractValidator<SaveExamMarkRequest>` enforcing `ExamCycleId > 0`, `ExamTypeId > 0`, `CourseId > 0`, `StudentId > 0`, and `MarksObtained >= 0`.

## Invariants
- Constructor guards `service` and `serviceProvider` with `ArgumentNullException.ThrowIfNull`.
- Class-level `[Authorize]` protects every endpoint.
- `UpsertDateSheet`, `DownloadHallTicketPdf`, and `SaveMark` catch `InvalidOperationException` and return HTTP 409 Conflict (`"Exam Clash Detected"`, `"Hall Ticket Withheld"`, `"Marks Submission Conflict"`) via `ApiEnvelope<T>.Fail`.
- `ImportMarksExcel` enforces `file != null`, `file.Length > 0`, and `file.Length <= 2 * 1024 * 1024` (2 MB), throwing `ArgumentException` otherwise.
- `UpsertDateSheet` and `SaveMark` resolve optional `IValidator<T>` from `IServiceProvider` and invoke `ValidateAndThrowAsync`.
- Correlation ID resolves from `HttpContext.Items[SecurityConstants.CorrelationIdHeader]` with fallback to `HttpContext.TraceIdentifier`.

## Side Effects
- Delegates exam configuration, hall tickets, marks, result processing/publishing, PDF rendering, and analytics to `IExamService`.
- `DownloadHallTicketPdf` and `DownloadGradeCardPdf` return `application/pdf` binary downloads (`cms-hall-ticket-{examCycleId}-{studentId}.pdf` and `cms-gradecard-{examCycleId}-{studentId}.pdf`).
- `ImportMarksExcel` opens and disposes a read stream on the uploaded `IFormFile`.
- Resolves `IValidator<T>` instances from `IServiceProvider`.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
