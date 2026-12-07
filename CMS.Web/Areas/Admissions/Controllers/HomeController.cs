// Author: Anushka
// Date: 2026-12-03
// Purpose: Thin MVC 5 BFF controller for Module 03 Admissions supporting public application/tracking and staff scrutiny/merit workflows.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using CMS.Models.Admissions;
using CMS.Models.Common;
using CMS.Web.Areas.Admissions.Models;
using CMS.Web.Infrastructure;
using Newtonsoft.Json;

namespace CMS.Web.Areas.Admissions.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private const string AdmissionsApi = "api/v1/admissions";

        [AllowAnonymous]
        [HttpGet]
        public async Task<ActionResult> Index(string tab = "apply", long? cycleId = null, string trackNo = "", string trackMobile = "")
        {
            string activeTab = string.IsNullOrWhiteSpace(tab) ? "apply" : tab.Trim().ToLowerInvariant();
            bool canViewScrutiny = User != null
                && User.Identity != null
                && User.Identity.IsAuthenticated
                && (User.IsInRole("SUPER_ADMIN") || User.IsInRole("PRINCIPAL") || User.IsInRole("REGISTRAR") || User.IsInRole("ACCOUNTANT"));

            if (activeTab == "scrutiny" && !canViewScrutiny)
            {
                return new HttpUnauthorizedResult();
            }

            AdmissionsWorkspaceViewModel model = new AdmissionsWorkspaceViewModel
            {
                ActiveTab = activeTab,
                SelectedCycleId = cycleId,
                TrackNo = trackNo ?? string.Empty,
                TrackMobile = trackMobile ?? string.Empty,
                StatusMessage = TempData["StatusMessage"] as string ?? string.Empty,
                ErrorMessage = TempData["ErrorMessage"] as string ?? string.Empty
            };

            try
            {
                Task<List<AdmissionCycleDto>> cyclesTask = GetApiAsync<List<AdmissionCycleDto>>(AdmissionsApi + "/cycles?activeOnly=true");
                Task<List<AdmissionApplicationDto>> appsTask = canViewScrutiny
                    ? TryGetApiAsync<List<AdmissionApplicationDto>>(AdmissionsApi + "/applications")
                    : Task.FromResult(new List<AdmissionApplicationDto>());
                Task<List<AdmissionAnalyticsItemDto>> analyticsTask = canViewScrutiny
                    ? TryGetApiAsync<List<AdmissionAnalyticsItemDto>>(AdmissionsApi + "/analytics")
                    : Task.FromResult(new List<AdmissionAnalyticsItemDto>());

                await Task.WhenAll(cyclesTask, appsTask, analyticsTask).ConfigureAwait(false);

                model.Cycles = cyclesTask.Result ?? new List<AdmissionCycleDto>();
                model.Applications = appsTask.Result ?? new List<AdmissionApplicationDto>();
                model.Analytics = analyticsTask.Result ?? new List<AdmissionAnalyticsItemDto>();

                if (!string.IsNullOrWhiteSpace(trackNo) && !string.IsNullOrWhiteSpace(trackMobile))
                {
                    model.TrackedApplication = await TryGetSingleAsync<AdmissionApplicationDto>(
                        AdmissionsApi + "/track?applicationNo=" + HttpUtility.UrlEncode(trackNo.Trim()) + "&mobile=" + HttpUtility.UrlEncode(trackMobile.Trim())).ConfigureAwait(false);
                }

                model.ApiConnected = true;
            }
            catch (Exception ex)
            {
                model.ApiConnected = false;
                if (string.IsNullOrWhiteSpace(model.ErrorMessage))
                {
                    model.ErrorMessage = "Admissions API error: " + ex.Message;
                }
            }

            return View(model);
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SubmitApplication(SubmitApplicationRequest request)
        {
            try
            {
                string json = JsonConvert.SerializeObject(request);
                using (HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Post, AdmissionsApi + "/apply"))
                {
                    req.Content = new StringContent(json, Encoding.UTF8, "application/json");
                    HttpResponseMessage resp = await CmsApiClientFactory.Instance.SendAsync(req).ConfigureAwait(false);
                    string body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                    ApiEnvelope<SubmitApplicationResultDto> env = JsonConvert.DeserializeObject<ApiEnvelope<SubmitApplicationResultDto>>(body);
                    if (resp.IsSuccessStatusCode && env != null && env.Success && env.Data != null)
                    {
                        TempData["StatusMessage"] = "Submitted! Application No: " + env.Data.ApplicationNo;
                        return RedirectToAction("Index", new { tab = "track", trackNo = env.Data.ApplicationNo, trackMobile = request.Mobile });
                    }
                    TempData["ErrorMessage"] = env != null && env.Error != null ? env.Error.Detail : "Application submission failed.";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Submission error: " + ex.Message;
            }

            return RedirectToAction("Index", new { tab = "apply" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> TransitionStage(long applicationId, string toStatus, string remarks)
        {
            await PostActionAsync(AdmissionsApi + "/applications/" + applicationId + "/stage", new TransitionScrutinyStageRequest { ToStatus = toStatus, Remarks = remarks }, "Application stage updated to " + toStatus + ".").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "scrutiny" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> GenerateMeritList(long cycleId)
        {
            await PostActionAsync(AdmissionsApi + "/cycles/" + cycleId + "/merit-list", new { }, "Open-First quota merit list generated.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "scrutiny" });
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> UploadDocument(long applicationId, string documentType, System.Web.HttpPostedFileBase documentFile, string trackNo, string trackMobile)
        {
            if (documentFile == null || documentFile.ContentLength <= 0 || documentFile.ContentLength > 2 * 1024 * 1024)
            {
                TempData["ErrorMessage"] = "Please select a valid document (PDF, JPG, or PNG up to 2 MB).";
                return RedirectToAction("Index", new { tab = "track", trackNo, trackMobile });
            }

            try
            {
                using (MultipartFormDataContent form = new MultipartFormDataContent())
                using (StreamContent fileContent = new StreamContent(documentFile.InputStream))
                {
                    fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(documentFile.ContentType ?? "application/octet-stream");
                    form.Add(fileContent, "file", System.IO.Path.GetFileName(documentFile.FileName));
                    string url = AdmissionsApi + "/applications/" + applicationId.ToString(CultureInfo.InvariantCulture) + "/documents?documentType=" + HttpUtility.UrlEncode(documentType ?? "Photo");
                    using (HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Post, url))
                    {
                        req.Content = form;
                        HttpResponseMessage resp = await CmsApiClientFactory.Instance.SendAsync(req).ConfigureAwait(false);
                        TempData[resp.IsSuccessStatusCode ? "StatusMessage" : "ErrorMessage"] = resp.IsSuccessStatusCode
                            ? "Document uploaded (" + documentType + ")."
                            : "Unable to upload document.";
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Upload error: " + ex.Message;
            }

            return RedirectToAction("Index", new { tab = "track", trackNo, trackMobile });
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> PayApplicationFee(long applicationId, string trackNo, string trackMobile)
        {
            string refCode = "RZP-ADM-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
            await PostActionAsync(
                AdmissionsApi + "/applications/" + applicationId.ToString(CultureInfo.InvariantCulture) + "/payment",
                new RecordApplicationPaymentRequest { PaymentReference = refCode },
                "Application fee paid (Ref: " + refCode + ").").ConfigureAwait(false);

            return RedirectToAction("Index", new { tab = "track", trackNo, trackMobile });
        }

        private async Task PostActionAsync(string url, object payload, string successText)
        {
            try
            {
                string json = JsonConvert.SerializeObject(payload);
                using (HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Post, url))
                {
                    req.Content = new StringContent(json, Encoding.UTF8, "application/json");
                    HttpResponseMessage resp = await CmsApiClientFactory.Instance.SendAsync(req).ConfigureAwait(false);
                    string body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                    ApiEnvelope<object> env = JsonConvert.DeserializeObject<ApiEnvelope<object>>(body);
                    if (resp.IsSuccessStatusCode && env != null && env.Success)
                    {
                        TempData["StatusMessage"] = successText;
                    }
                    else
                    {
                        TempData["ErrorMessage"] = env != null && env.Error != null ? env.Error.Detail : "Operation failed.";
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "API error: " + ex.Message;
            }
        }

        private static async Task<T> GetApiAsync<T>(string url)
        {
            HttpResponseMessage response = await CmsApiClientFactory.Instance.GetAsync(url).ConfigureAwait(false);
            string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(string.Format(CultureInfo.InvariantCulture, "API returned {0}.", (int)response.StatusCode));
            }
            ApiEnvelope<T> envelope = JsonConvert.DeserializeObject<ApiEnvelope<T>>(body);
            if (envelope == null || !envelope.Success)
            {
                throw new InvalidOperationException(envelope != null && envelope.Error != null ? envelope.Error.Detail : "API error.");
            }
            return envelope.Data;
        }

        private static async Task<T> TryGetApiAsync<T>(string url) where T : class, new()
        {
            try
            {
                return await GetApiAsync<T>(url).ConfigureAwait(false) ?? new T();
            }
            catch
            {
                return new T();
            }
        }

        private static async Task<T> TryGetSingleAsync<T>(string url) where T : class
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
    }
}
