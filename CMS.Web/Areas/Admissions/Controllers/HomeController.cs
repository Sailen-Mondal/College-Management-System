// Author: Anushka
// Date: 2026-12-03
// Purpose: Thin MVC 5 BFF controller for Module 03 Admissions supporting public application/tracking and staff scrutiny/merit workflows.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using CMS.Models.Admissions;
using CMS.Models.Common;
using CMS.Models.MasterData;
using CMS.Web.Areas.Admissions.Models;
using CMS.Web.Infrastructure;
using Newtonsoft.Json;

namespace CMS.Web.Areas.Admissions.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private const string AdmissionsApi = "api/v1/admissions";
        private static readonly Regex MobileFormatRegex = new Regex(@"^(?:\+91[\s\-]?)?[6-9]\d{9}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        [AllowAnonymous]
        [HttpGet]
        public async Task<ActionResult> Index(string tab = "apply", long? cycleId = null, string trackNo = "", string trackMobile = "")
        {
            string activeTab = string.IsNullOrWhiteSpace(tab) ? "apply" : tab.Trim().ToLowerInvariant();
            if (activeTab == "scrutiny" && !CanViewScrutiny())
            {
                return new HttpUnauthorizedResult();
            }

            AdmissionsWorkspaceViewModel model = await BuildWorkspaceViewModelAsync(activeTab, cycleId, trackNo, trackMobile).ConfigureAwait(false);
            return View(model);
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SubmitApplication(AdmissionsApplicationInputModel input)
        {
            AdmissionsApplicationInputModel form = input ?? new AdmissionsApplicationInputModel();
            form.FullName = (form.FullName ?? string.Empty).Trim();
            form.Category = string.IsNullOrWhiteSpace(form.Category) ? "General" : form.Category.Trim();
            form.City = (form.City ?? string.Empty).Trim();
            form.Email = (form.Email ?? string.Empty).Trim();
            form.Mobile = (form.Mobile ?? string.Empty).Trim();

            ValidateApplicationInput(form);

            if (!ModelState.IsValid)
            {
                AdmissionsWorkspaceViewModel invalidModel = await BuildWorkspaceViewModelAsync("apply", form.CycleId, string.Empty, string.Empty).ConfigureAwait(false);
                invalidModel.ApplicationForm = form;
                if (string.IsNullOrWhiteSpace(invalidModel.ErrorMessage))
                {
                    invalidModel.ErrorMessage = "Please fix the highlighted validation errors before submitting.";
                }
                return View("Index", invalidModel);
            }

            SubmitApplicationRequest request = new SubmitApplicationRequest
            {
                CycleId = form.CycleId.GetValueOrDefault(),
                FullName = form.FullName,
                Gender = string.IsNullOrWhiteSpace(form.Gender) ? "Male" : form.Gender.Trim(),
                IsPwD = form.IsPwD,
                Category = form.Category,
                DateOfBirth = form.DateOfBirth.GetValueOrDefault(),
                GuardianName = string.IsNullOrWhiteSpace(form.GuardianName) ? null : form.GuardianName.Trim(),
                GuardianMobile = string.IsNullOrWhiteSpace(form.GuardianMobile) ? null : form.GuardianMobile.Trim(),
                AddressLine = string.IsNullOrWhiteSpace(form.AddressLine) ? null : form.AddressLine.Trim(),
                City = string.IsNullOrWhiteSpace(form.City) ? null : form.City,
                State = string.IsNullOrWhiteSpace(form.State) ? null : form.State.Trim(),
                Email = form.Email,
                Mobile = form.Mobile,
                TwelfthPercent = form.TwelfthPercent.GetValueOrDefault(),
                EntranceScore = form.EntranceScore.GetValueOrDefault()
            };

            string errorSummary = string.Empty;
            try
            {
                string json = JsonConvert.SerializeObject(request);
                using (HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Post, AdmissionsApi + "/apply"))
                {
                    req.Content = new StringContent(json, Encoding.UTF8, "application/json");
                    HttpResponseMessage resp = await CmsApiClientFactory.Instance.SendAsync(req).ConfigureAwait(false);
                    string body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                    ApiEnvelope<SubmitApplicationResultDto> env = TryDeserializeEnvelope<SubmitApplicationResultDto>(body);
                    if (resp.IsSuccessStatusCode && env != null && env.Success && env.Data != null)
                    {
                        TempData["StatusMessage"] = "Submitted! Application No: " + env.Data.ApplicationNo;
                        return RedirectToAction("Index", new { tab = "track", trackNo = env.Data.ApplicationNo, trackMobile = form.Mobile });
                    }

                    errorSummary = ApplyProblemDetailsToModelState(env != null ? env.Error : null, "Application submission failed.");
                }
            }
            catch (Exception ex)
            {
                errorSummary = "Submission error: " + ex.Message;
            }

            AdmissionsWorkspaceViewModel failedModel = await BuildWorkspaceViewModelAsync("apply", form.CycleId, string.Empty, string.Empty).ConfigureAwait(false);
            failedModel.ApplicationForm = form;
            failedModel.ErrorMessage = errorSummary;
            return View("Index", failedModel);
        }

        private bool CanViewScrutiny()
        {
            return User != null
                && User.Identity != null
                && User.Identity.IsAuthenticated
                && (User.IsInRole("SUPER_ADMIN") || User.IsInRole("PRINCIPAL") || User.IsInRole("REGISTRAR") || User.IsInRole("HOD") || User.IsInRole("ACCOUNTANT"));
        }

        private async Task<AdmissionsWorkspaceViewModel> BuildWorkspaceViewModelAsync(string activeTab, long? cycleId, string trackNo, string trackMobile)
        {
            bool canViewScrutiny = CanViewScrutiny();
            string cleanTrackNo = (trackNo ?? string.Empty).Trim();
            string cleanTrackMobile = (trackMobile ?? string.Empty).Trim();

            AdmissionsWorkspaceViewModel model = new AdmissionsWorkspaceViewModel
            {
                ActiveTab = activeTab,
                SelectedCycleId = cycleId,
                TrackNo = cleanTrackNo,
                TrackMobile = cleanTrackMobile,
                StatusMessage = TempData["StatusMessage"] as string ?? string.Empty,
                ErrorMessage = TempData["ErrorMessage"] as string ?? string.Empty
            };

            try
            {
                Task<List<AdmissionCycleDto>> cyclesTask = GetApiAsync<List<AdmissionCycleDto>>(AdmissionsApi + "/cycles?activeOnly=" + (canViewScrutiny ? "false" : "true"));
                Task<List<AdmissionApplicationDto>> appsTask = canViewScrutiny
                    ? TryGetApiAsync<List<AdmissionApplicationDto>>(AdmissionsApi + "/applications")
                    : Task.FromResult(new List<AdmissionApplicationDto>());
                Task<List<AdmissionAnalyticsItemDto>> analyticsTask = canViewScrutiny
                    ? TryGetApiAsync<List<AdmissionAnalyticsItemDto>>(AdmissionsApi + "/analytics")
                    : Task.FromResult(new List<AdmissionAnalyticsItemDto>());
                Task<List<AcademicYearDto>> yearsTask = canViewScrutiny
                    ? TryGetApiAsync<List<AcademicYearDto>>("api/v1/master-data/academic-years")
                    : Task.FromResult(new List<AcademicYearDto>());
                Task<List<ProgramDto>> progsTask = canViewScrutiny
                    ? TryGetApiAsync<List<ProgramDto>>("api/v1/master-data/programs?activeOnly=true")
                    : Task.FromResult(new List<ProgramDto>());

                await Task.WhenAll(cyclesTask, appsTask, analyticsTask, yearsTask, progsTask).ConfigureAwait(false);

                model.Cycles = cyclesTask.Result ?? new List<AdmissionCycleDto>();
                model.Applications = appsTask.Result ?? new List<AdmissionApplicationDto>();
                model.Analytics = analyticsTask.Result ?? new List<AdmissionAnalyticsItemDto>();
                model.AcademicYears = yearsTask.Result ?? new List<AcademicYearDto>();
                model.Programs = progsTask.Result ?? new List<ProgramDto>();

                if (activeTab == "track" && (!string.IsNullOrWhiteSpace(cleanTrackNo) || !string.IsNullOrWhiteSpace(cleanTrackMobile)))
                {
                    if (string.IsNullOrWhiteSpace(cleanTrackNo) || string.IsNullOrWhiteSpace(cleanTrackMobile))
                    {
                        model.ErrorMessage = "Enter both Application Number and Registered Mobile number to check status.";
                    }
                    else if (!MobileFormatRegex.IsMatch(cleanTrackMobile))
                    {
                        model.ErrorMessage = "Enter a valid 10-digit registered mobile number (e.g. +919830011223).";
                    }
                    else
                    {
                        model.TrackedApplication = await TryGetSingleAsync<AdmissionApplicationDto>(
                            AdmissionsApi + "/track?applicationNo=" + HttpUtility.UrlEncode(cleanTrackNo) + "&mobile=" + HttpUtility.UrlEncode(cleanTrackMobile)).ConfigureAwait(false);
                    }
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

            return model;
        }

        private void ValidateApplicationInput(AdmissionsApplicationInputModel form)
        {
            if (string.IsNullOrWhiteSpace(form.FullName) || form.FullName.Length < 2)
            {
                if (!ModelState.ContainsKey("FullName") || ModelState["FullName"].Errors.Count == 0)
                {
                    ModelState.AddModelError("FullName", "Full name must be at least 2 characters.");
                }
            }

            if (!AdmissionsConstants.Categories.Contains(form.Category, StringComparer.OrdinalIgnoreCase))
            {
                ModelState.AddModelError("Category", "Please select a valid admission category.");
            }

            DateTime minDob = new DateTime(1940, 1, 1);
            DateTime maxDob = DateTime.Today.AddYears(-14);
            if (form.DateOfBirth.HasValue && (form.DateOfBirth.Value.Date < minDob || form.DateOfBirth.Value.Date > maxDob))
            {
                ModelState.AddModelError("DateOfBirth", "Date of birth must be between 01-Jan-1940 and at least 14 years ago.");
            }
        }

        private string ApplyProblemDetailsToModelState(ProblemDetailsDto error, string fallbackMessage)
        {
            if (error == null)
            {
                return fallbackMessage;
            }

            List<string> messages = new List<string>();
            if (error.Errors != null)
            {
                foreach (KeyValuePair<string, string[]> entry in error.Errors)
                {
                    if (entry.Value == null)
                    {
                        continue;
                    }

                    foreach (string msg in entry.Value)
                    {
                        if (!string.IsNullOrWhiteSpace(msg))
                        {
                            ModelState.AddModelError(entry.Key ?? string.Empty, msg);
                            messages.Add(msg);
                        }
                    }
                }
            }

            if (messages.Count > 0)
            {
                return string.Join(" ", messages);
            }

            return !string.IsNullOrWhiteSpace(error.Detail)
                ? error.Detail
                : (!string.IsNullOrWhiteSpace(error.Title) ? error.Title : fallbackMessage);
        }

        private static ApiEnvelope<T> TryDeserializeEnvelope<T>(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
            {
                return null;
            }

            try
            {
                return JsonConvert.DeserializeObject<ApiEnvelope<T>>(body);
            }
            catch (JsonException)
            {
                return null;
            }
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
        public async Task<ActionResult> SaveCycle(UpsertAdmissionCycleRequest request)
        {
            await PostActionAsync(AdmissionsApi + "/cycles", request, "Admission cycle saved.").ConfigureAwait(false);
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
                    string url = AdmissionsApi + "/applications/" + applicationId.ToString(CultureInfo.InvariantCulture)
                        + "/documents?documentType=" + HttpUtility.UrlEncode(documentType ?? "Photo")
                        + "&applicationNo=" + HttpUtility.UrlEncode(trackNo ?? string.Empty)
                        + "&mobile=" + HttpUtility.UrlEncode(trackMobile ?? string.Empty);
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
                new RecordApplicationPaymentRequest
                {
                    PaymentReference = refCode,
                    ApplicationNo = trackNo,
                    Mobile = trackMobile
                },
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
