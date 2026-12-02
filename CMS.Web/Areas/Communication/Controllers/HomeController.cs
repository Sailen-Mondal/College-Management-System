// Author: Anushka
// Date: 2026-12-02
// Purpose: Thin BFF MVC 5 controller for Module 12 Outbox monitoring, templates, and In-App SMS Sandbox.

using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web.Mvc;
using CMS.Models.Common;
using CMS.Models.Communication;
using CMS.Web.Areas.Communication.Models;
using CMS.Web.Infrastructure;
using Newtonsoft.Json;

namespace CMS.Web.Areas.Communication.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private const string ApiPrefix = "api/v1/communication";

        [HttpGet]
        public async Task<ActionResult> Index(string tab = "outbox")
        {
            CommunicationWorkspaceViewModel model = new CommunicationWorkspaceViewModel
            {
                ActiveTab = string.IsNullOrWhiteSpace(tab) ? "outbox" : tab.Trim().ToLowerInvariant(),
                StatusMessage = TempData["StatusMessage"] as string ?? string.Empty,
                ErrorMessage = TempData["ErrorMessage"] as string ?? string.Empty
            };

            try
            {
                Task<List<OutboxJobSummaryDto>> jobsTask = GetApiAsync<List<OutboxJobSummaryDto>>(ApiPrefix + "/outbox?maxRows=100");
                Task<List<NotificationTemplateDto>> templatesTask = GetApiAsync<List<NotificationTemplateDto>>(ApiPrefix + "/templates");
                Task<List<SmsSandboxMessageDto>> smsTask = GetApiAsync<List<SmsSandboxMessageDto>>(ApiPrefix + "/sms-sandbox?maxRows=50");

                await Task.WhenAll(jobsTask, templatesTask, smsTask).ConfigureAwait(false);

                model.OutboxJobs = jobsTask.Result ?? new List<OutboxJobSummaryDto>();
                model.Templates = templatesTask.Result ?? new List<NotificationTemplateDto>();
                model.SmsSandboxMessages = smsTask.Result ?? new List<SmsSandboxMessageDto>();
                model.ApiConnected = true;
            }
            catch (Exception ex)
            {
                model.ApiConnected = false;
                if (string.IsNullOrWhiteSpace(model.ErrorMessage))
                {
                    model.ErrorMessage = "CMS.Api is unavailable or requires Admin/Staff sign-in: " + ex.Message;
                }
            }

            return View(model);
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
            try
            {
                using (HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Post, $"{ApiPrefix}/outbox/{outboxJobId}/retry"))
                {
                    req.Content = new StringContent("{}", Encoding.UTF8, "application/json");
                    HttpResponseMessage response = await CmsApiClientFactory.Instance.SendAsync(req).ConfigureAwait(false);
                    if (response.IsSuccessStatusCode)
                    {
                        TempData["StatusMessage"] = $"Job #{outboxJobId} queued for retry.";
                    }
                    else
                    {
                        TempData["ErrorMessage"] = $"Retry failed with status {(int)response.StatusCode}.";
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Retry failed: " + ex.Message;
            }

            return RedirectToAction("Index", new { tab = "outbox" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SaveTemplate(UpsertNotificationTemplateRequest request)
        {
            try
            {
                string json = JsonConvert.SerializeObject(request);
                using (HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Post, ApiPrefix + "/templates"))
                {
                    req.Content = new StringContent(json, Encoding.UTF8, "application/json");
                    HttpResponseMessage response = await CmsApiClientFactory.Instance.SendAsync(req).ConfigureAwait(false);
                    string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    ApiEnvelope<long> envelope = JsonConvert.DeserializeObject<ApiEnvelope<long>>(body);

                    if (response.IsSuccessStatusCode && envelope != null && envelope.Success)
                    {
                        TempData["StatusMessage"] = "Notification template saved.";
                    }
                    else
                    {
                        TempData["ErrorMessage"] = envelope?.Error?.Detail ?? $"Template save failed with status {(int)response.StatusCode}.";
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Template save failed: " + ex.Message;
            }

            return RedirectToAction("Index", new { tab = "templates" });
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
    }
}
