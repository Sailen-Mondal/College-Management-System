# CMS.Database/comm/Tables

## Overview
Defines the relational tables for the communication and outbox (`comm`) schema, covering academic calendar events, helpdesk tickets and comments, in-app notifications, institutional notices and audience targeting, notification templates, transactional outbox queue jobs, and Dev/UAT SMS sandbox messages.

## Interface
- `[AcademicEvents.sql:comm.AcademicEvents]`: Institutional academic and campus event calendar (`AcademicEventId` PK, `AcademicYearId`, `DepartmentId`, `Title`, `EventType`, `Venue`, `StartDateTimeUtc`, `EndDateTimeUtc`, `IsAllDay`, `AudienceRoleCode`, `Status`; index `IX_comm_AcademicEvents_DateWindow`).
- `[HelpdeskTickets.sql:comm.HelpdeskTickets]`: Helpdesk and grievance tickets (`TicketId` PK, `TicketNumber` UQ, `RaisedByUserId`, `DepartmentId`, `Category`, `Priority`, `Subject`, `Status`, `AssignedToUserId`, `ResolvedAtUtc`, `ClosedAtUtc`; indexes `IX_comm_HelpdeskTickets_RaisedBy`, `IX_comm_HelpdeskTickets_StatusDept`).
- `[HelpdeskTicketComments.sql:comm.HelpdeskTicketComments]`: Chronological public replies and internal staff notes (`CommentId` PK, `TicketId`, `AuthorUserId`, `CommentText`, `IsInternalNote`; index `IX_comm_HelpdeskTicketComments_Ticket`).
- `[InAppNotifications.sql:comm.InAppNotifications]`: Per-user notification bell alerts (`InAppNotificationId` PK, `UserId`, `OutboxJobId`, `Title`, `Message`, `Category`, `LinkUrl`, `IsRead`, `ReadAtUtc`, `CorrelationId`; indexes `IX_comm_InAppNotifications_UserRead`, filtered unique `UX_comm_InAppNotifications_OutboxUser`).
- `[Notices.sql:comm.Notices]`: Institutional notices and circulars (`NoticeId` PK, `NoticeNumber` UQ, `Category`, `Priority`, `IsPinned`, `Status`, `AcademicYearId`, `PublishedAtUtc`, `ExpiresAtUtc`; index `IX_comm_Notices_StatusPublished`).
- `[NoticeTargets.sql:comm.NoticeTargets]`: Audience targeting rules per notice (`NoticeTargetId` PK, `NoticeId`, `TargetRoleCode`, `DepartmentId`, `ProgramId`, `BatchLabel`; index `IX_comm_NoticeTargets_Notice`).
- `[NotificationTemplates.sql:comm.NotificationTemplates]`: Configurable EMAIL/SMS/INAPP templates with optional DLT template IDs (`TemplateId` PK, `TemplateCode` UQ, `Channel`, `SubjectTemplate`, `BodyTemplate`, `DltTemplateId`, `IsActive`).
- `[OutboxJobs.sql:comm.OutboxJobs]`: Transactional outbox queue polled by `CMS.Worker` (`OutboxJobId` PK, `JobType`, `Channel`, `Recipient`, `PayloadJson`, `Status`, `AttemptCount`, `MaxAttempts`, `NextAttemptUtc`, `LockedBy`, `LockedUntilUtc`, `LastError`, `CorrelationId`, `ProcessedAtUtc`; filtered index `IX_comm_OutboxJobs_PendingClaim`).
- `[SmsSandboxMessages.sql:comm.SmsSandboxMessages]`: Dev/UAT rendered SMS sandbox log (`SmsSandboxMessageId` PK, `OutboxJobId`, `RecipientMobile`, `MessageText`, `JobType`, `DltTemplateId`, `CorrelationId`, `CreatedAtUtc`; index `IX_comm_SmsSandboxMessages_Created`).

## Invariants
- `comm.AcademicEvents` enforces `EndDateTimeUtc >= StartDateTimeUtc`, valid `EventType`, and `Status IN ('Scheduled','Completed','Cancelled')`.
- `comm.HelpdeskTickets` enforces `UQ_comm_HelpdeskTickets_Number`, valid `Category`/`Priority`/`Status` CHECK constraints, and FKs to `auth.Users` and `mst.Departments`.
- `comm.HelpdeskTicketComments` cascades delete from `comm.HelpdeskTickets(TicketId)` (`ON DELETE CASCADE`).
- `comm.InAppNotifications` enforces filtered unique index `UX_comm_InAppNotifications_OutboxUser` on `(OutboxJobId, UserId) WHERE OutboxJobId IS NOT NULL` to prevent duplicate outbox materialization.
- `comm.Notices` enforces `UQ_comm_Notices_NoticeNumber`, `ExpiresAtUtc >= PublishedAtUtc`, and `Status IN ('Draft','Published','Archived')`; `comm.NoticeTargets` cascades delete from `comm.Notices(NoticeId)`.
- `comm.NotificationTemplates` enforces `UQ_comm_NotificationTemplates_Code` and `Channel IN ('EMAIL','SMS','INAPP')`.
- `comm.OutboxJobs` enforces `Status IN ('Pending','Processing','Completed','Failed','DeadLetter')` and defaults `MaxAttempts = 5`.

## Side Effects
- Static DDL definitions creating nine `[comm]` schema tables, constraints, defaults, and indexes; no runtime data mutations.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
