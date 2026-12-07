# CMS.DataAccess/Communication

## Overview
Provides the ADO.NET repository contracts and stored-procedure implementations for Module 12 Communication, Outbox Processing, Notices, In-App Notifications, Academic Events, and Helpdesk (`comm` schema), shared by `CMS.Api` and `CMS.Worker`.

## Interface
- `[AcademicEventRepository.cs:IAcademicEventRepository]` and `[AcademicEventRepository.cs:SqlAcademicEventRepository]` - Manage academic calendar events via `comm.usp_COM_AcademicEvent_Upsert`, `comm.usp_COM_AcademicEvent_List`, `comm.usp_COM_AcademicEvent_GetById`, and `comm.usp_COM_AcademicEvent_UpdateStatus`.
- `[CommunicationReaderHelpers.cs:CommunicationReaderHelpers]` - Internal null-safe `SqlDataReader` and filter-trimming helpers shared across Communication repositories.
- `[CommunicationRepository.cs:OutboxEnqueueDto]`, `[CommunicationRepository.cs:ICommunicationRepository]`, and `[CommunicationRepository.cs:SqlCommunicationRepository]` - Manage outbox enqueue/monitoring, notification templates, and SMS sandbox entries via `comm.usp_COM_OutboxJob_Enqueue`, `comm.usp_COM_OutboxJob_List`, `comm.usp_COM_OutboxJob_RetryDeadLetter`, `comm.usp_COM_NotificationTemplate_List`, `comm.usp_COM_NotificationTemplate_GetByCode`, `comm.usp_COM_NotificationTemplate_Upsert`, `comm.usp_COM_SmsSandbox_Insert`, and `comm.usp_COM_SmsSandbox_List`.
- `[HelpdeskRepository.cs:IHelpdeskRepository]` and `[HelpdeskRepository.cs:SqlHelpdeskRepository]` - Manage grievance/helpdesk tickets and comments via `comm.usp_COM_HelpdeskTicket_Create`, `comm.usp_COM_HelpdeskTicket_List`, `comm.usp_COM_HelpdeskTicket_GetById`, `comm.usp_COM_HelpdeskTicket_UpdateStatus`, `comm.usp_COM_HelpdeskTicketComment_Add`, and `comm.usp_COM_HelpdeskTicketComment_List`.
- `[InAppNotificationRepository.cs:IInAppNotificationRepository]` and `[InAppNotificationRepository.cs:SqlInAppNotificationRepository]` - Manage notification bell feeds via `comm.usp_COM_InAppNotification_Create`, `comm.usp_COM_InAppNotification_Broadcast`, `comm.usp_COM_InAppNotification_CreateFromOutbox`, `comm.usp_COM_InAppNotification_ListByUser`, `comm.usp_COM_InAppNotification_GetUnreadCount`, `comm.usp_COM_InAppNotification_GetById`, and `comm.usp_COM_InAppNotification_MarkRead`.
- `[NoticeRepository.cs:INoticeRepository]` and `[NoticeRepository.cs:SqlNoticeRepository]` - Manage targeted notices and recipient resolution via `comm.usp_COM_Notice_Upsert`, `comm.usp_COM_Notice_List`, `comm.usp_COM_Notice_GetById`, `comm.usp_COM_Notice_UpdateStatus`, and `comm.usp_COM_Notice_GetTargetRecipients`.
- `[OutboxRepository.cs:OutboxJobDto]`, `[OutboxRepository.cs:IOutboxRepository]`, and `[OutboxRepository.cs:SqlOutboxRepository]` - Worker-facing outbox claim and status transitions via `comm.usp_COM_OutboxJob_ClaimBatch`, `comm.usp_COM_OutboxJob_MarkComplete`, and `comm.usp_COM_OutboxJob_MarkFailed`.

## Invariants
- All five repository classes require a non-null `ISqlHelper` instance at construction.
- `SqlOutboxRepository.ClaimBatchAsync` normalizes `batchSize <= 0` to `20`, blank `workerId` to `"cms-worker-default"`, and `lockDurationSeconds <= 0` to `120`.
- `SqlOutboxRepository.MarkFailedAsync` replaces blank error messages with `"Outbox processing failed."`, truncates errors at `2000` characters, and defaults non-positive `retryDelaySeconds` to `60`.
- `SqlNoticeRepository` serializes and deserializes notice target lists using `JsonSerializerDefaults.Web` (`null` when empty).

## Side Effects
- Reads and mutates outbox job locks/statuses, notification templates, SMS sandbox logs, notices, in-app notifications, academic events, and helpdesk tickets/comments in the `[comm]` SQL schema.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
