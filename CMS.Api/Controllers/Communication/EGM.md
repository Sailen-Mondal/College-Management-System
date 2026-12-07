# Communication Controllers

## Overview
REST API v1 controllers, shared controller base helpers, FluentValidation request validators, and an optional embedded background outbox drain service for Module 12 Communication (notification templates, outbox queue/retry/drain, SMS sandbox, targeted notices, in-app notifications, academic calendar events, and helpdesk tickets).

## Interface
- `[CommunicationApiControllerBase.cs:CommunicationApiControllerBase]` - abstract `ControllerBase` providing `ValidateAsync<T>(T model, CancellationToken)` and `GetCorrelationId()`.
- `[CommunicationController.cs:CommunicationController]` - `[ApiController]`, `[Authorize(Policy = "RequireAdminStaff")]`, `[Route("api/v1/communication")]`; endpoints: `ListTemplates` (`GET templates`), `UpsertTemplate` (`POST templates`), `ListOutboxJobs` (`GET outbox`), `EnqueueTemplated` (`POST outbox/enqueue-templated`), `EnqueueRaw` (`POST outbox/enqueue`), `RetryDeadLetter` (`POST outbox/{outboxJobId:long}/retry`), `DrainOutbox` (`POST outbox/drain`), `ListSmsSandbox` (`GET sms-sandbox`).
- `[EventsController.cs:EventsController]` - `[ApiController]`, `[Authorize]`, `[Route("api/v1/communication/events")]`; endpoints: `ListEvents` (`GET`), `GetEventById` (`GET {academicEventId:long}`), `UpsertEvent` (`POST`, policy `RequireCommManage`), `UpdateEventStatus` (`PATCH {academicEventId:long}/status`, policy `RequireCommManage`).
- `[HelpdeskController.cs:HelpdeskController]` - `[ApiController]`, `[Authorize]`, `[Route("api/v1/communication/helpdesk")]`; endpoints: `ListTickets` (`GET tickets`), `GetTicketDetail` (`GET tickets/{ticketId:long}`), `CreateTicket` (`POST tickets`), `AddComment` (`POST tickets/{ticketId:long}/comments`), `UpdateTicketStatus` (`PATCH tickets/{ticketId:long}/status`).
- `[NoticesController.cs:NoticesController]` - `[ApiController]`, `[Authorize]`, `[Route("api/v1/communication/notices")]`; endpoints: `ListNotices` (`GET`), `GetNoticeById` (`GET {noticeId:long}`), `UpsertNotice` (`POST`, policy `RequireCommManage`), `UpdateNoticeStatus` (`PATCH {noticeId:long}/status`, policy `RequireCommManage`).
- `[NotificationsController.cs:NotificationsController]` - `[ApiController]`, `[Authorize]`, `[Route("api/v1/communication/notifications")]`; endpoints: `ListMyNotifications` (`GET`), `GetUnreadCount` (`GET unread-count`), `MarkAsRead` (`POST {inAppNotificationId:long}/read`), `MarkAllAsRead` (`POST read-all`), `CreateNotification` (`POST`, policy `RequireCommManage`).
- `[CommunicationValidators.cs:UpsertNotificationTemplateValidator]` - `AbstractValidator<UpsertNotificationTemplateRequest>`.
- `[CommunicationValidators.cs:EnqueueTemplatedNotificationValidator]` - `AbstractValidator<EnqueueTemplatedNotificationRequest>`.
- `[CommunicationValidators.cs:EnqueueRawNotificationValidator]` - `AbstractValidator<EnqueueRawNotificationRequest>`.
- `[CommunicationValidators.cs:UpsertNoticeValidator]` - `AbstractValidator<UpsertNoticeRequest>`.
- `[CommunicationValidators.cs:UpdateNoticeStatusValidator]` - `AbstractValidator<UpdateNoticeStatusRequest>`.
- `[CommunicationValidators.cs:CreateInAppNotificationValidator]` - `AbstractValidator<CreateInAppNotificationRequest>`.
- `[CommunicationValidators.cs:UpsertAcademicEventValidator]` - `AbstractValidator<UpsertAcademicEventRequest>`.
- `[CommunicationValidators.cs:UpdateAcademicEventStatusValidator]` - `AbstractValidator<UpdateAcademicEventStatusRequest>`.
- `[CommunicationValidators.cs:CreateHelpdeskTicketValidator]` - `AbstractValidator<CreateHelpdeskTicketRequest>`.
- `[CommunicationValidators.cs:AddHelpdeskCommentValidator]` - `AbstractValidator<AddHelpdeskCommentRequest>`.
- `[CommunicationValidators.cs:UpdateHelpdeskTicketStatusValidator]` - `AbstractValidator<UpdateHelpdeskTicketStatusRequest>`.
- `[EmbeddedOutboxHostedService.cs:EmbeddedOutboxHostedService]` - `BackgroundService` implementing `ExecuteAsync(CancellationToken stoppingToken)`.

## Invariants
- All controller constructors and `EmbeddedOutboxHostedService` guard dependencies with `ArgumentNullException.ThrowIfNull`.
- `CommunicationController` requires `[Authorize(Policy = "RequireAdminStaff")]`; `EventsController`, `HelpdeskController`, `NoticesController`, and `NotificationsController` require `[Authorize]` at class level, with management mutations requiring `[Authorize(Policy = "RequireCommManage")]`.
- `ValidateAsync<T>` resolves optional `IValidator<T>` from `IServiceProvider` and runs `ValidateAndThrowAsync` on all POST/PATCH request-body endpoints.
- `CommunicationController.EnqueueTemplated` defaults `request.CorrelationId` to `GetCorrelationId()` when blank; `EnqueueRaw` trims `JobType`/`Channel`/`Recipient`, uppercases `Channel`, serializes payload with `JsonSerializerDefaults.Web`, and falls back to `GetCorrelationId()`; `DrainOutbox` uses worker ID `"cms-api-ondemand-{Environment.MachineName}"` and 120s lease.
- `HelpdeskController.AddComment` and `UpdateTicketStatus` catch `InvalidOperationException` and return HTTP 409 Conflict via `ApiEnvelope<T>.Fail`.
- `CommunicationValidators` enforce domain enum membership (`NotificationChannels.All`, `NoticeCategories.All`, `NoticePriorities.All`, `NoticeStatuses.All`, `InAppNotificationCategories.All`, `AcademicEventTypes.All`, `AcademicEventStatuses.All`, `HelpdeskCategories.All`, `HelpdeskPriorities.All`, `HelpdeskStatuses.All`, `SecurityConstants.Roles.All`) and `EndDateTimeUtc >= StartDateTimeUtc` on events.
- `EmbeddedOutboxHostedService` defaults `Outbox:PollingIntervalSeconds` to 120s (clamped to minimum 30s), skips execution unless `Outbox:RunEmbeddedInApi` is `true`, drains batches of 20 with worker ID `"cms-api-embedded-{Environment.MachineName}"` and 120s lease, and handles non-cancellation exceptions without crashing the host.

## Side Effects
- Delegates template, outbox, SMS sandbox, event, helpdesk, notice, and in-app notification operations to `ITemplatedNotificationService`, `INotificationDispatcher`, `IOutboxDrainCoordinator`, `IAcademicEventService`, `IHelpdeskService`, `INoticeService`, and `IInAppNotificationService`.
- `CommunicationController.EnqueueTemplated` mutates `request.CorrelationId` when null or whitespace.
- `EmbeddedOutboxHostedService` runs a `PeriodicTimer` background loop calling `IOutboxDrainCoordinator.DrainBatchAsync` and logs via `ILogger<EmbeddedOutboxHostedService>`.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
