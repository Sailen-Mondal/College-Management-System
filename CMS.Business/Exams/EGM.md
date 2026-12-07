# Exams (`CMS.Business/Exams`)

## Overview
Implements Module 08 (Examinations and Results) business logic (`FR-EXM-01..08`), including exam type/cycle/date-sheet management, 3-tier hall ticket eligibility evaluation (attendance, fee dues, and Principal/Registrar/SuperAdmin override) with PDF generation, marks entry, ClosedXML Excel marks import, marks locking, moderation, CBCS weighted result/SGPA/CGPA processing, result publication with email notifications, grade card PDF rendering, and exam cycle analytics.

## Interface
- `[IExamService.cs:IExamService]`: Public service contract (`ListTypesAsync`, `UpsertTypeAsync`, `ListCyclesAsync`, `UpsertCycleAsync`, `ListDateSheetAsync`, `UpsertDateSheetAsync`, `ListHallTicketsAsync`, `EvaluateAndIssueHallTicketAsync`, `RenderHallTicketPdfAsync`, `ListMarksAsync`, `SaveMarkAsync`, `ImportMarksExcelAsync`, `LockMarksAsync`, `ModerateMarkAsync`, `ProcessCycleResultsAsync`, `PublishCycleResultsAsync`, `ListResultsAsync`, `RenderGradeCardPdfAsync`, `GetResultAnalyticsAsync`).
- `[ExamService.cs:ExamService]`: Sealed implementation of `IExamService` taking `IExamRepository`, `IMasterDataRepository`, `IStudentRepository`, `IAttendanceEligibilityReader`, `IFeeDuesGateway`, `IPdfDocumentRenderer`, and optional `ICurrentUserContext`, `IAuditService`, and `INotificationDispatcher`.
- Subdirectories: None.

## Invariants
- `[ExamService.cs:ExamService]`: Throws `ArgumentNullException` if `repository`, `masterDataRepository`, `studentRepository`, `attendanceReader`, `feeDuesGateway`, or `pdfRenderer` is null.
- `[ExamService.cs:EnsureExamControllerOrAdmin]`: When authenticated, requires `EXAM_CONTROLLER`, `SUPER_ADMIN`, `PRINCIPAL`, or `REGISTRAR` for exam setup, date sheets, hall ticket evaluation, moderation, result processing/publishing, and analytics.
- `[ExamService.cs:EnsureMarksMarkerOrController]`: When authenticated, requires `FACULTY`, `HOD`, `EXAM_CONTROLLER`, `SUPER_ADMIN`, `PRINCIPAL`, or `REGISTRAR` for marks listing, entry, import, and locking.
- `[ExamService.cs:EvaluateAndIssueHallTicketAsync]`: Throws `KeyNotFoundException` if exam cycle or student is missing; requires `PRINCIPAL`, `SUPER_ADMIN`, or `REGISTRAR` when `IsPrincipalOverride` with non-whitespace `OverrideReason` is requested; evaluates attendance (`Eligible` or `CondonationApproved`) and fee clearance into `Issued`, `BlockedBoth`, `BlockedAttendance`, or `BlockedFees`.
- `[ExamService.cs:RenderHallTicketPdfAsync]`: Throws `KeyNotFoundException` if ticket does not exist and `InvalidOperationException` if `EligibilityStatus != "Issued"`.
- `[ExamService.cs:EnforceStudentOrWardReadScope]`: Restricts `STUDENT` to own `StudentId` and `PARENT` to `WardStudentIds` for hall tickets, results, and grade cards; forces `publishedOnly = true` on results and grade cards for student/parent callers.
- `[ExamService.cs:ProcessCycleResultsAsync]`: Computes weighted score out of 100 rounded to 2 decimals; forces `("F", 0.00m, false)` if all marks are absent or any mark is flagged UFM; maps regulation grading bands (or CBCS fallback) to `Withheld`, `Backlog`, or `Pass` and SGPA/CGPA.

## Side Effects
- Database reads/writes through `IExamRepository`, `IMasterDataRepository`, `IStudentRepository`, `IAttendanceEligibilityReader`, and `IFeeDuesGateway`.
- ClosedXML `.xlsx` stream parsing (`XLWorkbook`) in `ImportMarksExcelAsync`.
- In-memory PDF rendering via `IPdfDocumentRenderer.RenderDocument` in `RenderHallTicketPdfAsync` and `RenderGradeCardPdfAsync`.
- Audit trail writes via optional `IAuditService.WriteAsync` across setup, date-sheet, hall ticket evaluation, marks import/lock/moderation, and result processing/publishing (`SaveMarkAsync` does not emit an audit entry).
- Email outbox queueing via optional `INotificationDispatcher.EnqueueAsync` (`JobType = "EXM_RESULT_PUBLISHED"`, `Channel = "EMAIL"`) in `PublishCycleResultsAsync` when students have email addresses.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
