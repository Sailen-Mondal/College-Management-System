# CMS.Models.Communication

## Overview
Defines dependency-free constants and DTO contracts for Module 12 Communication (`FR-COM-01..04`), covering notification templates, transactional outbox jobs, SMS sandbox logs, in-app notifications, helpdesk tickets and comments, targeted notices, and academic calendar events.

## Interface
- `[CommunicationDtos.cs:NotificationChannels]` and `[CommunicationDtos.cs:OutboxJobStatuses]`: Channel constants (`EMAIL`, `SMS`, `INAPP`) and job status constants (`Pending`, `Processing`, `Completed`, `Failed`, `DeadLetter`).
- `[CommunicationDtos.cs:NotificationTemplateDto]`, `[CommunicationDtos.cs:UpsertNotificationTemplateRequest]`, `[CommunicationDtos.cs:OutboxJobSummaryDto]`, `[CommunicationDtos.cs:EnqueueTemplatedNotificationRequest]`, `[CommunicationDtos.cs:EnqueueRawNotificationRequest]`, `[CommunicationDtos.cs:SmsSandboxMessageDto]`, and `[CommunicationDtos.cs:OutboxDrainResultDto]`: Template, outbox queue, SMS sandbox, and drain summary contracts.
- `[CommunicationModuleConstants.cs:NoticeCategories]`, `NoticePriorities`, `NoticeStatuses`, `AcademicEventTypes`, `AcademicEventStatuses`, `HelpdeskCategories`, `HelpdeskPriorities`, `HelpdeskStatuses`, and `InAppNotificationCategories`: Static constant classes with `All` arrays for notice, event, helpdesk, and notification taxonomies.
- `[InAppAndHelpdeskDtos.cs:InAppNotificationDto]`, `UnreadNotificationCountDto`, `CreateInAppNotificationRequest`: In-app notification feed and broadcast creation contracts.
- `[InAppAndHelpdeskDtos.cs:HelpdeskTicketDto]`, `HelpdeskTicketCommentDto`, `HelpdeskTicketDetailDto`, `CreateHelpdeskTicketRequest`, `AddHelpdeskCommentRequest`, `UpdateHelpdeskTicketStatusRequest`: Helpdesk ticketing and comment workflow contracts.
- `[NoticeAndEventDtos.cs:NoticeTargetDto]`, `NoticeTargetInput`, `NoticeDto`, `UpsertNoticeRequest`, `UpdateNoticeStatusRequest`, `NoticeRecipientDto`: Targeted notice publishing and recipient resolution contracts.
- `[NoticeAndEventDtos.cs:AcademicEventDto]`, `UpsertAcademicEventRequest`, `UpdateAcademicEventStatusRequest`: Academic calendar event CRUD and status transition contracts.

## Invariants
- `[CommunicationDtos.cs:EnqueueTemplatedNotificationRequest.Tokens]` initializes its `Dictionary<string, string>` using `StringComparer.OrdinalIgnoreCase`.
- Remaining DTOs and constant classes are pure dependency-free POCOs with no runtime validation attributes.

## Side Effects
- None.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
