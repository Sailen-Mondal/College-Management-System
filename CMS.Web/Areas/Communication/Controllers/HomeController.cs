// Author: Anushka
// Date: 2026-12-03
// Purpose: Thin BFF MVC 5 controller for Module 12 Notices, Notification Bell, Events Calendar, Helpdesk Tickets, Outbox, Templates, and SMS Sandbox.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web.Mvc;
using CMS.Models.Common;
using CMS.Models.Communication;
using CMS.Models.MasterData;
using CMS.Web.Areas.Communication.Models;
using CMS.Web.Infrastructure;
using Newtonsoft.Json;

namespace CMS.Web.Areas.Communication.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private const string ApiPrefix = "api/v1/communication";
        private const string MasterApiPrefix = "api/v1/master-data";

        [HttpGet]
        public async Task<ActionResult> Index(
            string tab = "notices",
            string category = null,
            string status = null,
            string search = null,
            long? noticeId = null,
            long? ticketId = null)
        {
            string normalizedTab = string.IsNullOrWhiteSpace(tab) ? "notices" : tab.Trim().ToLowerInvariant();
            CommunicationWorkspaceViewModel model = new CommunicationWorkspaceViewModel
            {
                ActiveTab = normalizedTab,
                FilterCategory = category,
                FilterStatus = status,
                SearchTerm = search,
                SelectedNoticeId = noticeId,
                SelectedTicketId = ticketId,
                StatusMessage = TempData["StatusMessage"] as string ?? string.Empty,
                ErrorMessage = TempData["ErrorMessage"] as string ?? string.Empty
            };

            bool canManageCommunication = CanManageCommunication();
            bool canViewOutboxAdmin = CanViewOutboxAdmin();

            try
            {
                Task<UnreadNotificationCountDto> unreadTask = GetApiAsync<UnreadNotificationCountDto>(ApiPrefix + "/notifications/unread-count");
                Task<List<InAppNotificationDto>> notificationsTask = GetApiAsync<List<InAppNotificationDto>>(ApiPrefix + "/notifications?maxRows=50");
                Task<List<AcademicEventDto>> eventsTask = GetApiAsync<List<AcademicEventDto>>(
                    BuildQuery(ApiPrefix + "/events", ("eventType", normalizedTab == "events" ? category : null), ("status", normalizedTab == "events" ? status : null)));
                Task<List<HelpdeskTicketDto>> ticketsTask = GetApiAsync<List<HelpdeskTicketDto>>(
                    BuildQuery(ApiPrefix + "/helpdesk/tickets", ("category", normalizedTab == "helpdesk" ? category : null), ("status", normalizedTab == "helpdesk" ? status : null), ("searchTerm", normalizedTab == "helpdesk" ? search : null)));

                // Only request managementView when the signed-in user holds a communication management role
                // so student/faculty visits do not trigger NoticeService UnauthorizedAccessException.
                Task<List<NoticeDto>> managedNoticesTask = canManageCommunication
                    ? TryGetApiAsync<List<NoticeDto>>(
                        BuildQuery(ApiPrefix + "/notices", ("managementView", true), ("includeExpired", true), ("category", normalizedTab == "notices" ? category : null), ("status", normalizedTab == "notices" ? status : null), ("searchTerm", normalizedTab == "notices" ? search : null)))
                    : Task.FromResult<List<NoticeDto>>(null);

                Task<List<DepartmentDto>> deptsTask = TryGetApiAsync<List<DepartmentDto>>(MasterApiPrefix + "/departments?activeOnly=true");
                Task<List<ProgramDto>> progsTask = TryGetApiAsync<List<ProgramDto>>(MasterApiPrefix + "/programs?activeOnly=true");
                Task<List<AcademicYearDto>> yearsTask = TryGetApiAsync<List<AcademicYearDto>>(MasterApiPrefix + "/academic-years");

                Task<List<OutboxJobSummaryDto>> jobsTask = canViewOutboxAdmin
                    ? TryGetApiAsync<List<OutboxJobSummaryDto>>(ApiPrefix + "/outbox?maxRows=100")
                    : Task.FromResult<List<OutboxJobSummaryDto>>(null);
                Task<List<NotificationTemplateDto>> templatesTask = canViewOutboxAdmin
                    ? TryGetApiAsync<List<NotificationTemplateDto>>(ApiPrefix + "/templates")
                    : Task.FromResult<List<NotificationTemplateDto>>(null);
                Task<List<SmsSandboxMessageDto>> smsTask = canViewOutboxAdmin
                    ? TryGetApiAsync<List<SmsSandboxMessageDto>>(ApiPrefix + "/sms-sandbox?maxRows=50")
                    : Task.FromResult<List<SmsSandboxMessageDto>>(null);

                await Task.WhenAll(
                    unreadTask,
                    notificationsTask,
                    eventsTask,
                    ticketsTask,
                    managedNoticesTask,
                    deptsTask,
                    progsTask,
                    yearsTask,
                    jobsTask,
                    templatesTask,
                    smsTask).ConfigureAwait(false);

                model.UnreadNotificationCount = unreadTask.Result != null ? unreadTask.Result.UnreadCount : 0;
                model.Notifications = notificationsTask.Result ?? new List<InAppNotificationDto>();
                model.Events = eventsTask.Result ?? new List<AcademicEventDto>();
                model.Tickets = ticketsTask.Result ?? new List<HelpdeskTicketDto>();

                if (managedNoticesTask.Result != null)
                {
                    model.CanManageCommunication = true;
                    model.Notices = managedNoticesTask.Result;
                }
                else
                {
                    model.CanManageCommunication = false;
                    model.Notices = await GetApiAsync<List<NoticeDto>>(
                        BuildQuery(ApiPrefix + "/notices", ("category", normalizedTab == "notices" ? category : null), ("searchTerm", normalizedTab == "notices" ? search : null)))
                        .ConfigureAwait(false) ?? new List<NoticeDto>();
                }

                if (noticeId.HasValue && noticeId.Value > 0)
                {
                    model.SelectedNotice = await TryGetApiAsync<NoticeDto>(ApiPrefix + "/notices/" + noticeId.Value).ConfigureAwait(false);
                }

                if (ticketId.HasValue && ticketId.Value > 0)
                {
                    model.SelectedTicketDetail = await TryGetApiAsync<HelpdeskTicketDetailDto>(ApiPrefix + "/helpdesk/tickets/" + ticketId.Value).ConfigureAwait(false);
                }

                model.Departments = deptsTask.Result ?? new List<DepartmentDto>();
                model.Programs = progsTask.Result ?? new List<ProgramDto>();
                model.AcademicYears = yearsTask.Result ?? new List<AcademicYearDto>();

                if (jobsTask.Result != null || templatesTask.Result != null || smsTask.Result != null)
                {
                    model.CanViewOutboxAdmin = true;
                    model.OutboxJobs = jobsTask.Result ?? new List<OutboxJobSummaryDto>();
                    model.Templates = templatesTask.Result ?? new List<NotificationTemplateDto>();
                    model.SmsSandboxMessages = smsTask.Result ?? new List<SmsSandboxMessageDto>();
                }

                model.ApiConnected = true;
            }
            catch (Exception ex)
            {
                model.ApiConnected = false;
                if (string.IsNullOrWhiteSpace(model.ErrorMessage))
                {
                    model.ErrorMessage = "CMS.Api is unavailable or requires sign-in: " + ex.Message;
                }
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SaveNotice(
            long? noticeId,
            string noticeNumber,
            string title,
            string category,
            string priority,
            string summary,
            string body,
            bool isPinned = false,
            string status = "Published",
            long? academicYearId = null,
            string expiresDate = null,
            string targetRoleCode = null,
            long? targetDepartmentId = null,
            long? targetProgramId = null,
            string targetBatchLabel = null,
            bool dispatchEmailOutbox = false,
            bool dispatchInAppNotification = false,
            string emailRecipientsCsv = null)
        {
            DateTime? expiresUtc = null;
            DateTime parsedExpiry;
            if (!string.IsNullOrWhiteSpace(expiresDate) && DateTime.TryParse(expiresDate, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out parsedExpiry))
            {
                expiresUtc = parsedExpiry.ToUniversalTime();
            }

            List<NoticeTargetInput> targets = new List<NoticeTargetInput>();
            if (!string.IsNullOrWhiteSpace(targetRoleCode)
                || targetDepartmentId.HasValue
                || targetProgramId.HasValue
                || !string.IsNullOrWhiteSpace(targetBatchLabel))
            {
                targets.Add(new NoticeTargetInput
                {
                    TargetRoleCode = string.IsNullOrWhiteSpace(targetRoleCode) ? "ALL" : targetRoleCode.Trim(),
                    DepartmentId = targetDepartmentId,
                    ProgramId = targetProgramId,
                    BatchLabel = string.IsNullOrWhiteSpace(targetBatchLabel) ? null : targetBatchLabel.Trim()
                });
            }

            List<string> explicitEmails = new List<string>();
            if (!string.IsNullOrWhiteSpace(emailRecipientsCsv))
            {
                string[] parts = emailRecipientsCsv.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string part in parts)
                {
                    string trimmed = part.Trim();
                    if (!string.IsNullOrWhiteSpace(trimmed))
                    {
                        explicitEmails.Add(trimmed);
                    }
                }
            }

            UpsertNoticeRequest payload = new UpsertNoticeRequest
            {
                NoticeId = noticeId,
                NoticeNumber = noticeNumber,
                Title = title ?? string.Empty,
                Category = string.IsNullOrWhiteSpace(category) ? NoticeCategories.General : category,
                Priority = string.IsNullOrWhiteSpace(priority) ? NoticePriorities.Normal : priority,
                Summary = summary,
                Body = body ?? string.Empty,
                IsPinned = isPinned,
                Status = string.IsNullOrWhiteSpace(status) ? NoticeStatuses.Published : status,
                AcademicYearId = academicYearId,
                ExpiresAtUtc = expiresUtc,
                Targets = targets,
                DispatchEmailOutbox = dispatchEmailOutbox,
                DispatchInAppNotification = dispatchInAppNotification,
                EmailRecipients = explicitEmails
            };

            return await ExecuteJsonAsync(HttpMethod.Post, ApiPrefix + "/notices", payload, "Notice saved.", "notices").ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> UpdateNoticeStatus(long noticeId, string newStatus, bool dispatchEmailOutbox = false, bool dispatchInAppNotification = false)
        {
            UpdateNoticeStatusRequest payload = new UpdateNoticeStatusRequest
            {
                NewStatus = newStatus ?? NoticeStatuses.Published,
                DispatchEmailOutbox = dispatchEmailOutbox,
                DispatchInAppNotification = dispatchInAppNotification
            };

            return await ExecuteJsonAsync(new HttpMethod("PATCH"), $"{ApiPrefix}/notices/{noticeId}/status", payload, $"Notice updated to {payload.NewStatus}.", "notices").ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> MarkNotificationRead(long inAppNotificationId)
        {
            return await ExecuteJsonAsync(HttpMethod.Post, $"{ApiPrefix}/notifications/{inAppNotificationId}/read", new { }, "Notification marked as read.", "notifications").ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> MarkAllNotificationsRead()
        {
            return await ExecuteJsonAsync(HttpMethod.Post, ApiPrefix + "/notifications/read-all", new { }, "All notifications marked as read.", "notifications").ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SendInAppNotification(CreateInAppNotificationRequest request)
        {
            return await ExecuteJsonAsync(HttpMethod.Post, ApiPrefix + "/notifications", request, "In-app notification sent.", "notifications").ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SaveEvent(
            long? academicEventId,
            long? academicYearId,
            long? departmentId,
            string title,
            string eventType,
            string description,
            string venue,
            string startDateTime,
            string endDateTime,
            bool isAllDay = false,
            string audienceRoleCode = "ALL",
            string status = "Scheduled")
        {
            DateTime startUtc = ParseUtcOrDefault(startDateTime, DateTime.UtcNow.Date.AddHours(9));
            DateTime endUtc = ParseUtcOrDefault(endDateTime, startUtc.AddHours(2));

            UpsertAcademicEventRequest payload = new UpsertAcademicEventRequest
            {
                AcademicEventId = academicEventId,
                AcademicYearId = academicYearId,
                DepartmentId = departmentId,
                Title = title ?? string.Empty,
                EventType = string.IsNullOrWhiteSpace(eventType) ? AcademicEventTypes.Academic : eventType,
                Description = description,
                Venue = venue,
                StartDateTimeUtc = startUtc,
                EndDateTimeUtc = endUtc,
                IsAllDay = isAllDay,
                AudienceRoleCode = audienceRoleCode,
                Status = string.IsNullOrWhiteSpace(status) ? AcademicEventStatuses.Scheduled : status
            };

            return await ExecuteJsonAsync(HttpMethod.Post, ApiPrefix + "/events", payload, "Academic event saved.", "events").ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> UpdateEventStatus(long academicEventId, string newStatus)
        {
            return await ExecuteJsonAsync(
                new HttpMethod("PATCH"),
                $"{ApiPrefix}/events/{academicEventId}/status",
                new UpdateAcademicEventStatusRequest { NewStatus = newStatus ?? AcademicEventStatuses.Scheduled },
                $"Event status updated to {newStatus}.",
                "events").ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> CreateTicket(CreateHelpdeskTicketRequest request)
        {
            return await ExecuteJsonAsync(HttpMethod.Post, ApiPrefix + "/helpdesk/tickets", request, "Helpdesk ticket submitted.", "helpdesk").ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> AddTicketComment(long ticketId, AddHelpdeskCommentRequest request)
        {
            return await ExecuteJsonAsync(
                HttpMethod.Post,
                $"{ApiPrefix}/helpdesk/tickets/{ticketId}/comments",
                request,
                "Reply added to ticket thread.",
                "helpdesk",
                ticketId).ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> UpdateTicketStatus(long ticketId, UpdateHelpdeskTicketStatusRequest request)
        {
            return await ExecuteJsonAsync(
                new HttpMethod("PATCH"),
                $"{ApiPrefix}/helpdesk/tickets/{ticketId}/status",
                request,
                $"Ticket status updated to {request?.NewStatus}.",
                "helpdesk",
                ticketId).ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> DrainNow()
        {
            try
            {
                using (HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Post, ApiPrefix + "/outbox/drain?batchSize=20"))
                {
                    req.Content = new StringContent("{}", Encoding.UTF8, "application/json");
                    HttpResponseMessage response = await CmsApiClientFactory.Instance.SendAsync(req).ConfigureAwait(false);
                    string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    ApiEnvelope<OutboxDrainResultDto> envelope = JsonConvert.DeserializeObject<ApiEnvelope<OutboxDrainResultDto>>(body);

                    if (response.IsSuccessStatusCode && envelope != null && envelope.Success && envelope.Data != null)
                    {
                        TempData["StatusMessage"] = $"Outbox drained: {envelope.Data.ClaimedCount} claimed ({envelope.Data.SucceededCount} succeeded, {envelope.Data.FailedCount} failed).";
                    }
                    else
                    {
                        TempData["ErrorMessage"] = envelope?.Error?.Detail ?? $"Drain failed with status {(int)response.StatusCode}.";
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Drain failed: " + ex.Message;
            }

            return RedirectToAction("Index", new { tab = "outbox" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> RetryJob(long outboxJobId)
        {
            return await ExecuteJsonAsync(HttpMethod.Post, $"{ApiPrefix}/outbox/{outboxJobId}/retry", new { }, $"Job #{outboxJobId} queued for retry.", "outbox").ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SaveTemplate(UpsertNotificationTemplateRequest request)
        {
            return await ExecuteJsonAsync(HttpMethod.Post, ApiPrefix + "/templates", request, "Notification template saved.", "templates").ConfigureAwait(false);
        }

        private async Task<ActionResult> ExecuteJsonAsync(HttpMethod method, string url, object payload, string successMessage, string tab, long? ticketId = null)
        {
            try
            {
                string json = JsonConvert.SerializeObject(payload);
                using (HttpRequestMessage req = new HttpRequestMessage(method, url))
                {
                    req.Content = new StringContent(json, Encoding.UTF8, "application/json");
                    HttpResponseMessage response = await CmsApiClientFactory.Instance.SendAsync(req).ConfigureAwait(false);
                    string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    ApiEnvelope<object> envelope = JsonConvert.DeserializeObject<ApiEnvelope<object>>(body);

                    if (response.IsSuccessStatusCode && envelope != null && envelope.Success)
                    {
                        TempData["StatusMessage"] = successMessage;
                    }
                    else
                    {
                        TempData["ErrorMessage"] = ExtractErrorMessage(envelope?.Error, response);
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Request failed: " + ex.Message;
            }

            return RedirectToAction("Index", new { tab, ticketId });
        }

        private static async Task<T> GetApiAsync<T>(string url)
        {
            HttpResponseMessage response = await CmsApiClientFactory.Instance.GetAsync(url).ConfigureAwait(false);
            string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"API returned {(int)response.StatusCode} ({response.ReasonPhrase}).");
            }

            ApiEnvelope<T> envelope = JsonConvert.DeserializeObject<ApiEnvelope<T>>(body);
            if (envelope == null || !envelope.Success)
            {
                throw new InvalidOperationException(envelope?.Error?.Detail ?? "Unexpected API envelope failure.");
            }

            return envelope.Data;
        }

        private static async Task<T> TryGetApiAsync<T>(string url) where T : class
        {
            try
            {
                return await GetApiAsync<T>(url).ConfigureAwait(false);
            }
            catch
            {
                return null;
            }
        }

        private static string BuildQuery(string basePath, params (string Key, object Value)[] pairs)
        {
            List<string> queryParts = new List<string>();
            foreach ((string key, object value) in pairs)
            {
                if (value != null)
                {
                    string text = Convert.ToString(value, CultureInfo.InvariantCulture);
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        queryParts.Add(Uri.EscapeDataString(key) + "=" + Uri.EscapeDataString(text));
                    }
                }
            }

            return queryParts.Count == 0 ? basePath : basePath + "?" + string.Join("&", queryParts);
        }

        private static DateTime ParseUtcOrDefault(string input, DateTime fallback)
        {
            DateTime parsed;
            if (!string.IsNullOrWhiteSpace(input) && DateTime.TryParse(input, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out parsed))
            {
                return parsed.ToUniversalTime();
            }

            return fallback;
        }

        private static string ExtractErrorMessage(ProblemDetailsDto error, HttpResponseMessage response)
        {
            if (error != null && !string.IsNullOrWhiteSpace(error.Detail))
            {
                return error.Detail;
            }

            if (error != null && !string.IsNullOrWhiteSpace(error.Title))
            {
                return error.Title;
            }

            return $"API request failed with status {(int)response.StatusCode} ({response.ReasonPhrase}).";
        }

        private bool CanManageCommunication()
        {
            return User != null
                && User.Identity != null
                && User.Identity.IsAuthenticated
                && (User.IsInRole(SecurityConstants.SUPER_ADMIN)
                    || User.IsInRole(SecurityConstants.PRINCIPAL)
                    || User.IsInRole(SecurityConstants.REGISTRAR)
                    || User.IsInRole(SecurityConstants.HOD));
        }

        private bool CanViewOutboxAdmin()
        {
            return User != null
                && User.Identity != null
                && User.Identity.IsAuthenticated
                && (User.IsInRole(SecurityConstants.SUPER_ADMIN)
                    || User.IsInRole(SecurityConstants.PRINCIPAL)
                    || User.IsInRole(SecurityConstants.REGISTRAR));
        }
    }
}
