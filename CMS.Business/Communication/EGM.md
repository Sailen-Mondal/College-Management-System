# Communication (`CMS.Business/Communication`)

## Overview
Implements Module 12 (Communication, Outbox Notifications, Academic Events, and Helpdesk) business services, DI extensions, configuration options, channel dispatchers, and batch outbox drain coordination. Supports targeted notices (`NoticeService`), user inbox notifications (`InAppNotificationService`), academic calendar events (`AcademicEventService`), helpdesk/grievance tickets (`HelpdeskService`), templated/direct outbox queueing (`NotificationDispatcher`), and Email/SMS-Sandbox/In-App delivery (`OutboxChannelDispatchers`, `OutboxJobProcessor`, `OutboxDrainCoordinator`).

## Interface
- `[AcademicEventService.cs:IAcademicEventService]` & `[AcademicEventService.cs:AcademicEventService]`: Academic event listing, retrieval, upsert, and status updates (`ListEventsAsync`, `GetEventByIdAsync`, `UpsertEventAsync`, `UpdateEventStatusAsync`).
- `[NoticeService.cs:INoticeService]` & `[NoticeService.cs:NoticeService]`: Targeted notice/circular listing, retrieval, upsert, and status updates (`ListNoticesAsync`, `GetNoticeByIdAsync`, `UpsertNoticeAsync`, `UpdateNoticeStatusAsync`).
- `[InAppNotificationService.cs:IInAppNotificationService]` & `[InAppNotificationService.cs:InAppNotificationService]`: User inbox and broadcast notification operations (`ListMyNotificationsAsync`, `GetMyUnreadCountAsync`, `MarkAsReadAsync`, `MarkAllAsReadAsync`, `CreateNotificationAsync`).
- `[HelpdeskService.cs:IHelpdeskService]` & `[HelpdeskService.cs:HelpdeskService]`: Grievance/helpdesk ticket creation, listing, detail retrieval, commenting, and workflow state transitions (`CreateTicketAsync`, `ListTicketsAsync`, `GetTicketDetailAsync`, `AddCommentAsync`, `UpdateTicketStatusAsync`).
- `[NotificationDispatcher.cs:ITemplatedNotificationService]`, `[NotificationDispatcher.cs:NotificationDispatcher]`, & `[NotificationDispatcher.cs:OutboxMessagePayload]`: Implements `INotificationDispatcher` and `ITemplatedNotificationService` (`EnqueueAsync`, `EnqueueFromTemplateAsync`, `ListTemplatesAsync`, `UpsertTemplateAsync`, `ListOutboxJobsAsync`, `RetryDeadLetterJobAsync`, `ListSmsSandboxAsync`, `RenderTokens`).
- `[OutboxChannelDispatchers.cs:IEmailChannelSender]`, `[OutboxChannelDispatchers.cs:ISmsChannelSender]`, `[OutboxChannelDispatchers.cs:IInAppChannelSender]`, `[OutboxChannelDispatchers.cs:SmtpEmailChannelSender]`, `[OutboxChannelDispatchers.cs:SmsSandboxChannelSender]`, & `[OutboxChannelDispatchers.cs:InAppChannelSender]`: Outbox channel delivery adapters.
- `[OutboxJobProcessor.cs:IOutboxJobProcessor]`, `[OutboxJobProcessor.cs:IOutboxDrainCoordinator]`, `[OutboxJobProcessor.cs:OutboxJobProcessor]`, & `[OutboxJobProcessor.cs:OutboxDrainCoordinator]`: Per-job channel routing and locked batch drain coordination.
- `[NotificationOptions.cs:NotificationOptions]`, `[NotificationOptions.cs:SmtpChannelOptions]`, & `[NotificationOptions.cs:SmsChannelOptions]`: Strongly-typed `"Notifications"` options.
- `[CommunicationBusinessExtensions.cs:CommunicationBusinessExtensions]`: DI registration (`AddCommunicationCoreServices`, `AddCommunicationWorkspaceServices`).
- `[CommunicationServiceHelpers.cs:CommunicationServiceHelpers]`: Internal shared RBAC, validation, truncation, and audit helpers used across Communication services.
- Subdirectories: None.

## Invariants
- Required repository/sender dependencies throw `ArgumentNullException` on construction; `HelpdeskService` and `InAppNotificationService` user-inbox methods require an authenticated caller with `UserId > 0` (`UnauthorizedAccessException`).
- `[NoticeService.cs:NoticeService]` & `[AcademicEventService.cs:AcademicEventService]`: Non-managers see only published/active non-expired/non-cancelled items matching their role and department; managers (`SUPER_ADMIN`, `PRINCIPAL`, `REGISTRAR`, `HOD`) are enforced, with HODs restricted to their own `DepartmentId` for targets, edits, and event status updates. Published notices cannot have `ExpiresAtUtc < UtcNow.AddMinutes(-5)`.
- `[HelpdeskService.cs:HelpdeskService]`: Enforces IDOR ticket access (admin, department HOD, assigned handler, or ticket raiser); blocks internal notes (`IsInternalNote`) and assignment fields for non-managers; blocks comments on `Closed` tickets (`InvalidOperationException`); enforces valid `IsValidStatusTransition` transitions across `Open`, `InProgress`, `AwaitingInfo`, `Resolved`, `Reopened`, and `Closed`.
- `[InAppNotificationService.cs:InAppNotificationService]`: `MarkAsReadAsync` enforces `existing.UserId == callerUserId` (`UnauthorizedAccessException`); `CreateNotificationAsync` enforces communication manager role and HOD department scope.
- `[NotificationDispatcher.cs:NotificationDispatcher]`: Validates channels against `NotificationChannels.All` (`EMAIL`, `SMS`, `INAPP`), fixes `MaxAttempts = 5` on enqueue, renders `{{token}}` placeholders while preserving unknown keys, and validates `outboxJobId > 0` on dead-letter retries.
- `[OutboxChannelDispatchers.cs:SmtpEmailChannelSender]` / `[OutboxJobProcessor.cs:OutboxDrainCoordinator]`: `SmtpEmailChannelSender` is a no-op when SMTP is disabled or `Host` is blank; `OutboxJobProcessor` falls back to raw `PayloadJson` when JSON deserialization fails; `OutboxDrainCoordinator` catches non-cancellation failures and retries with linear backoff capped at `3600` seconds.

## Side Effects
- Database reads/writes through `INoticeRepository`, `IAcademicEventRepository`, `IHelpdeskRepository`, `IInAppNotificationRepository`, `ICommunicationRepository`, and `IOutboxRepository`.
- Audit trail writes via optional `IAuditService.WriteAsync` across notice, event, helpdesk, and in-app notification mutations.
- Outbox job enqueueing (`INotificationDispatcher`) and in-app notification creation (`IInAppNotificationRepository`) on published notices, plus in-app notifications on helpdesk comments and status updates.
- External SMTP network email sends via `SmtpClient.SendMailAsync` in `SmtpEmailChannelSender`, SMS sandbox inserts in `SmsSandboxChannelSender`, and in-app materialization in `InAppChannelSender`.
- DI service registrations added in `CommunicationBusinessExtensions`.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
