// Author: Anushka
// Date: 2026-12-03
// Purpose: Thin MVC 5 BFF controller for Module 08 Examinations and Results delegating to CMS.Api.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web.Mvc;
using CMS.Models.Common;
using CMS.Models.Exams;
using CMS.Models.Students;
using CMS.Web.Areas.Exams.Models;
using CMS.Web.Infrastructure;
using Newtonsoft.Json;

namespace CMS.Web.Areas.Exams.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private const string ExamsApi = "api/v1/exams";
        private const string StudentsApi = "api/v1/students";

        [HttpGet]
        public async Task<ActionResult> Index(string tab = "datesheet", long? cycleId = null)
        {
            ExamWorkspaceViewModel model = new ExamWorkspaceViewModel
            {
                ActiveTab = string.IsNullOrWhiteSpace(tab) ? "datesheet" : tab.Trim().ToLowerInvariant(),
                SelectedCycleId = cycleId,
                StatusMessage = TempData["StatusMessage"] as string ?? string.Empty,
                ErrorMessage = TempData["ErrorMessage"] as string ?? string.Empty
            };

            try
            {
                List<ExamCycleDto> cycles = await GetApiAsync<List<ExamCycleDto>>(ExamsApi + "/cycles").ConfigureAwait(false);
                model.Cycles = cycles ?? new List<ExamCycleDto>();
                if (!model.SelectedCycleId.HasValue && model.Cycles.Count > 0)
                {
                    model.SelectedCycleId = model.Cycles[0].ExamCycleId;
                }

                long cid = model.SelectedCycleId ?? 0;
                Task<List<ExamTypeDto>> typesTask = GetApiAsync<List<ExamTypeDto>>(ExamsApi + "/types");
                Task<List<ExamDateSheetItemDto>> dsTask = GetApiAsync<List<ExamDateSheetItemDto>>(ExamsApi + "/datesheets" + (cid > 0 ? "?examCycleId=" + cid : string.Empty));
                Task<List<HallTicketDto>> htTask = TryGetApiAsync<List<HallTicketDto>>(ExamsApi + "/hall-tickets" + (cid > 0 ? "?examCycleId=" + cid : string.Empty));
                Task<List<ExamMarkDto>> marksTask = TryGetApiAsync<List<ExamMarkDto>>(ExamsApi + "/marks" + (cid > 0 ? "?examCycleId=" + cid : string.Empty));
                Task<List<StudentSemesterResultDto>> resTask = TryGetApiAsync<List<StudentSemesterResultDto>>(ExamsApi + "/results" + (cid > 0 ? "?examCycleId=" + cid : string.Empty));
                Task<List<StudentProfileDto>> stuTask = TryGetApiAsync<List<StudentProfileDto>>(StudentsApi);

                await Task.WhenAll(typesTask, dsTask, htTask, marksTask, resTask, stuTask).ConfigureAwait(false);

                model.Types = typesTask.Result ?? new List<ExamTypeDto>();
                model.DateSheet = dsTask.Result ?? new List<ExamDateSheetItemDto>();
                model.HallTickets = htTask.Result ?? new List<HallTicketDto>();
                model.Marks = marksTask.Result ?? new List<ExamMarkDto>();
                model.Results = resTask.Result ?? new List<StudentSemesterResultDto>();
                model.Students = stuTask.Result ?? new List<StudentProfileDto>();
                if (cid > 0)
                {
                    model.Analytics = await TryGetSingleAsync<ExamAnalyticsDto>(ExamsApi + "/cycles/" + cid + "/analytics").ConfigureAwait(false);
                }

                model.ApiConnected = true;
            }
            catch (Exception ex)
            {
                model.ApiConnected = false;
                if (string.IsNullOrWhiteSpace(model.ErrorMessage))
                {
                    model.ErrorMessage = "Exams API error: " + ex.Message;
                }
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> EvaluateHallTicket(EvaluateHallTicketRequest request)
        {
            await PostActionAsync(ExamsApi + "/hall-tickets/evaluate", request, "Hall ticket eligibility evaluated.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "halltickets", cycleId = request.ExamCycleId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ProcessResults(long examCycleId)
        {
            await PostActionAsync(ExamsApi + "/cycles/" + examCycleId + "/process-results", new { }, "CBCS SGPA/CGPA results processed.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "results", cycleId = examCycleId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> PublishResults(long examCycleId)
        {
            await PostActionAsync(ExamsApi + "/cycles/" + examCycleId + "/publish-results", new { }, "Exam cycle results published to Student Portal.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "results", cycleId = examCycleId });
        }

        [HttpGet]
        public async Task<ActionResult> DownloadHallTicketPdf(long examCycleId, long studentId)
        {
            HttpResponseMessage resp = await CmsApiClientFactory.Instance.GetAsync(ExamsApi + "/hall-tickets/" + examCycleId + "/" + studentId + "/pdf").ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                TempData["ErrorMessage"] = "Hall ticket download failed or blocked.";
                return RedirectToAction("Index", new { tab = "halltickets", cycleId = examCycleId });
            }
            return File(await resp.Content.ReadAsByteArrayAsync().ConfigureAwait(false), "application/pdf", string.Format(CultureInfo.InvariantCulture, "cms-hall-ticket-{0}.pdf", studentId));
        }

        [HttpGet]
        public async Task<ActionResult> DownloadGradeCardPdf(long examCycleId, long studentId)
        {
            HttpResponseMessage resp = await CmsApiClientFactory.Instance.GetAsync(ExamsApi + "/results/" + examCycleId + "/" + studentId + "/pdf").ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                TempData["ErrorMessage"] = "Grade card download failed.";
                return RedirectToAction("Index", new { tab = "results", cycleId = examCycleId });
            }
            return File(await resp.Content.ReadAsByteArrayAsync().ConfigureAwait(false), "application/pdf", string.Format(CultureInfo.InvariantCulture, "cms-gradecard-{0}.pdf", studentId));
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
