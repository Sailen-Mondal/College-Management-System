# CMS.Web/Areas/Communication/Controllers

## Overview
Thin ASP.NET MVC 5 BFF controller layer for Module 12 (Communication and Outbox). Manages notice board publishing, in-app notifications, academic calendar events, helpdesk tickets/comments, outbox draining/retries, notification templates, and SMS sandbox inspection via `CMS.Api`.

## Interface
- `HomeController.cs:HomeController` - `[Authorize]` MVC `Controller` for Communication Hub operations.
- `HomeController.cs:HomeController.Index(string tab = "notices", string category = null, string status = null, string search = null, long? noticeId = null, long? ticketId = null)` - `[HttpGet]` loads notifications, notices, events, helpdesk tickets, master-data lookups, optional notice/ticket details, and admin outbox/template/SMS sandbox lists.
- `HomeController.cs:HomeController.SaveNotice(...)` - `[HttpPost, ValidateAntiForgeryToken]` creates/updates notices (`POST api/v1/communication/notices`).
- `HomeController.cs:HomeController.UpdateNoticeStatus(long noticeId, string newStatus, bool dispatchEmailOutbox = false, bool dispatchInAppNotification = false)` - `[HttpPost, ValidateAntiForgeryToken]` patches notice status.
- `HomeController.cs:HomeController.MarkNotificationRead(long inAppNotificationId)` and `MarkAllNotificationsRead()` - `[HttpPost, ValidateAntiForgeryToken]` mark user notifications read.
- `HomeController.cs:HomeController.SendInAppNotification(CreateInAppNotificationRequest request)` - `[HttpPost, ValidateAntiForgeryToken]` sends direct in-app notifications.
- `HomeController.cs:HomeController.SaveEvent(...)` and `UpdateEventStatus(long academicEventId, string newStatus)` - `[HttpPost, ValidateAntiForgeryToken]` create/update academic calendar events.
- `HomeController.cs:HomeController.CreateTicket(CreateHelpdeskTicketRequest request)`, `AddTicketComment(long ticketId, AddHelpdeskCommentRequest request)`, and `UpdateTicketStatus(long ticketId, UpdateHelpdeskTicketStatusRequest request)` - `[HttpPost, ValidateAntiForgeryToken]` manage helpdesk ticket workflows.
- `HomeController.cs:HomeController.DrainNow()`, `RetryJob(long outboxJobId)`, and `SaveTemplate(UpsertNotificationTemplateRequest request)` - `[HttpPost, ValidateAntiForgeryToken]` operate outbox jobs and notification templates.

## Invariants
- Requires `[Authorize]` across all actions and `[ValidateAntiForgeryToken]` on all 13 POST actions.
- BFF capability flags (`CanManageCommunication`, `CanViewOutboxAdmin`) are inferred from `TryGetApiAsync` probes against `CMS.Api` RBAC-protected endpoints without failing the workspace page load.
- Category, status, and search filters are scoped strictly to the active tab (`notices`, `events`, or `helpdesk`); detail fetches run only when `noticeId > 0` or `ticketId > 0`.

## Side Effects
- Executes HTTP GET, POST, and PATCH calls via `CmsApiClientFactory.Instance` to `api/v1/communication/*` and `api/v1/master-data/*`.
- Reads and writes `TempData["StatusMessage"]` and `TempData["ErrorMessage"]`.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
