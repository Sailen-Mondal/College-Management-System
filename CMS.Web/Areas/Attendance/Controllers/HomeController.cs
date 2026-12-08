// Author: Anushka
// Date: 2026-12-03
// Purpose: Thin BFF MVC 5 controller for Module 07 Attendance delegating all API calls to CMS.Api.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using CMS.Models.Attendance;
using CMS.Models.Common;
using CMS.Models.MasterData;
using CMS.Models.Timetable;
using CMS.Web.Areas.Attendance.Models;
using CMS.Web.Infrastructure;
using Newtonsoft.Json;

namespace CMS.Web.Areas.Attendance.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private const string AttendanceApi = "api/v1/attendance";
        private const string MasterApi = "api/v1/master-data";
        private const string TimetableApi = "api/v1/timetable";

        [HttpGet]
        public async Task<ActionResult> Index(
            string tab = "rollcall",
            long? academicYearId = null,
            long? timetableEntryId = null,
            DateTime? attendanceDate = null,
            int? yearNumber = null,
            int? monthNumber = null)
        {
            DateTime istNow = DateTime.UtcNow.AddMinutes(330);
            int effYear = yearNumber.HasValue && yearNumber.Value >= 2000 && yearNumber.Value <= 2100 ? yearNumber.Value : istNow.Year;
            int effMonth = monthNumber.HasValue && monthNumber.Value >= 1 && monthNumber.Value <= 12 ? monthNumber.Value : istNow.Month;

            AttendanceWorkspaceViewModel model = new AttendanceWorkspaceViewModel
            {
                ActiveTab = string.IsNullOrWhiteSpace(tab) ? "rollcall" : tab.Trim().ToLowerInvariant(),
                SelectedAcademicYearId = academicYearId,
                SelectedTimetableEntryId = timetableEntryId,
                SelectedDate = (attendanceDate ?? istNow).Date,
                SelectedYear = effYear,
                SelectedMonth = effMonth,
                StatusMessage = TempData["StatusMessage"] as string ?? string.Empty,
                ErrorMessage = TempData["ErrorMessage"] as string ?? string.Empty
            };

            try
            {
                List<AcademicYearDto> years = await GetApiAsync<List<AcademicYearDto>>(MasterApi + "/academic-years").ConfigureAwait(false);
                model.AcademicYears = years ?? new List<AcademicYearDto>();
                if (!model.SelectedAcademicYearId.HasValue && model.AcademicYears.Count > 0)
                {
                    AcademicYearDto active = model.AcademicYears.FirstOrDefault(y => y.IsCurrentDefault) ?? model.AcademicYears[0];
                    model.SelectedAcademicYearId = active.AcademicYearId;
                }

                long yearId = model.SelectedAcademicYearId ?? 0;
                Task<List<TimetableEntryDto>> entriesTask = GetApiAsync<List<TimetableEntryDto>>(TimetableApi + "/entries?academicYearId=" + yearId);
                Task<List<AttendanceSessionSummaryDto>> sessionsTask = GetApiAsync<List<AttendanceSessionSummaryDto>>(AttendanceApi + "/sessions?academicYearId=" + yearId);
                Task<List<StudentSubjectAttendanceDto>> shortageTask = GetApiAsync<List<StudentSubjectAttendanceDto>>(AttendanceApi + "/shortage?academicYearId=" + yearId);
                Task<List<DailyAbsenteeItemDto>> absenteesTask = GetApiAsync<List<DailyAbsenteeItemDto>>(AttendanceApi + "/daily-absentees?academicYearId=" + yearId + "&attendanceDate=" + model.SelectedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                Task<List<ExamAttendanceEligibilityDto>> eligTask = yearId > 0
                    ? GetApiAsync<List<ExamAttendanceEligibilityDto>>(AttendanceApi + "/exam-eligibility?academicYearId=" + yearId)
                    : Task.FromResult(new List<ExamAttendanceEligibilityDto>());
                Task<List<CondonationRequestDto>> condTask = GetApiAsync<List<CondonationRequestDto>>(AttendanceApi + "/condonations?academicYearId=" + yearId);
                Task<List<BiometricPunchLogDto>> bioTask = GetApiAsync<List<BiometricPunchLogDto>>(AttendanceApi + "/biometric/logs?maxRows=50");
                Task<List<MonthlyRegisterEntryDto>> monthlyTask = yearId > 0
                    ? GetApiAsync<List<MonthlyRegisterEntryDto>>(string.Format(CultureInfo.InvariantCulture, "{0}/monthly-register?academicYearId={1}&yearNumber={2}&monthNumber={3}", AttendanceApi, yearId, effYear, effMonth))
                    : Task.FromResult(new List<MonthlyRegisterEntryDto>());

                await Task.WhenAll(entriesTask, sessionsTask, shortageTask, absenteesTask, eligTask, condTask, bioTask, monthlyTask).ConfigureAwait(false);

                model.TimetableEntries = entriesTask.Result ?? new List<TimetableEntryDto>();
                model.Sessions = sessionsTask.Result ?? new List<AttendanceSessionSummaryDto>();
                model.ShortageList = shortageTask.Result ?? new List<StudentSubjectAttendanceDto>();
                model.DailyAbsentees = absenteesTask.Result ?? new List<DailyAbsenteeItemDto>();
                model.EligibilitySummary = eligTask.Result ?? new List<ExamAttendanceEligibilityDto>();
                model.Condonations = condTask.Result ?? new List<CondonationRequestDto>();
                model.BiometricLogs = bioTask.Result ?? new List<BiometricPunchLogDto>();
                model.MonthlyRegister = monthlyTask.Result ?? new List<MonthlyRegisterEntryDto>();

                if (!model.SelectedTimetableEntryId.HasValue && model.TimetableEntries.Count > 0)
                {
                    model.SelectedTimetableEntryId = model.TimetableEntries[0].TimetableEntryId;
                }

                if (model.SelectedTimetableEntryId.HasValue && yearId > 0)
                {
                    TimetableEntryDto chosen = model.TimetableEntries.FirstOrDefault(e => e.TimetableEntryId == model.SelectedTimetableEntryId.Value);
                    if (chosen != null)
                    {
                        model.Roster = await GetApiAsync<List<StudentRosterItemDto>>(
                            AttendanceApi + "/roster?academicYearId=" + yearId + "&sectionId=" + chosen.SectionId + "&labBatchCode=" + HttpUtility.UrlEncode(chosen.LabBatchCode))
                            .ConfigureAwait(false) ?? new List<StudentRosterItemDto>();
                    }

                    AttendanceSessionSummaryDto existingSession = model.Sessions.FirstOrDefault(s =>
                        s.TimetableEntryId == model.SelectedTimetableEntryId.Value
                        && s.AttendanceDate.Date == model.SelectedDate.Date);
                    if (existingSession != null)
                    {
                        try
                        {
                            AttendanceSessionDetailDto detail = await GetApiAsync<AttendanceSessionDetailDto>(AttendanceApi + "/sessions/" + existingSession.SessionId).ConfigureAwait(false);
                            if (detail != null && detail.Records != null)
                            {
                                model.SavedMarkings = detail.Records.ToDictionary(r => r.StudentId, r => r);
                            }
                        }
                        catch
                        {
                        }
                    }
                }

                model.ApiConnected = true;
            }
            catch (Exception ex)
            {
                model.ApiConnected = false;
                if (string.IsNullOrWhiteSpace(model.ErrorMessage))
                {
                    model.ErrorMessage = "Attendance API error: " + ex.Message;
                }
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> CaptureAttendance(
            long timetableEntryId,
            DateTime attendanceDate,
            bool isHodOverride,
            string overrideReason,
            List<StudentAttendanceMarkInput> markings,
            long? academicYearId)
        {
            CapturePeriodAttendanceRequest payload = new CapturePeriodAttendanceRequest
            {
                TimetableEntryId = timetableEntryId,
                AttendanceDate = attendanceDate,
                IsHodOverride = isHodOverride,
                OverrideReason = overrideReason,
                Markings = markings ?? new List<StudentAttendanceMarkInput>()
            };

            try
            {
                string json = JsonConvert.SerializeObject(payload);
                using (HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Post, AttendanceApi + "/capture"))
                {
                    req.Content = new StringContent(json, Encoding.UTF8, "application/json");
                    HttpResponseMessage resp = await CmsApiClientFactory.Instance.SendAsync(req).ConfigureAwait(false);
                    string body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                    ApiEnvelope<CapturePeriodAttendanceResultDto> env = JsonConvert.DeserializeObject<ApiEnvelope<CapturePeriodAttendanceResultDto>>(body);
                    if (resp.IsSuccessStatusCode && env != null && env.Success && env.Data != null)
                    {
                        TempData["StatusMessage"] = string.Format(CultureInfo.InvariantCulture, "Saved {0} markings (Session #{1}, {2} shortage alert(s) queued).", env.Data.MarkedCount, env.Data.SessionId, env.Data.AlertsDispatchedCount);
                    }
                    else
                    {
                        TempData["ErrorMessage"] = env?.Error?.Detail ?? "Capture failed.";
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Capture failed: " + ex.Message;
            }

            return RedirectToAction("Index", new { tab = "rollcall", academicYearId, timetableEntryId, attendanceDate = attendanceDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SubmitCondonation(CreateCondonationRequest request)
        {
            try
            {
                string json = JsonConvert.SerializeObject(request);
                using (HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Post, AttendanceApi + "/condonations"))
                {
                    req.Content = new StringContent(json, Encoding.UTF8, "application/json");
                    HttpResponseMessage resp = await CmsApiClientFactory.Instance.SendAsync(req).ConfigureAwait(false);
                    string body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                    ApiEnvelope<long> env = JsonConvert.DeserializeObject<ApiEnvelope<long>>(body);
                    TempData[resp.IsSuccessStatusCode ? "StatusMessage" : "ErrorMessage"] = resp.IsSuccessStatusCode
                        ? "Condonation request submitted."
                        : (env?.Error?.Detail ?? "Condonation request failed.");
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Condonation error: " + ex.Message;
            }

            return RedirectToAction("Index", new { tab = "eligibility", academicYearId = request?.AcademicYearId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ReviewCondonation(long condonationRequestId, string status, string reviewerRemarks, long? academicYearId)
        {
            try
            {
                string json = JsonConvert.SerializeObject(new ReviewCondonationRequest { Status = status, ReviewerRemarks = reviewerRemarks });
                using (HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Post, AttendanceApi + "/condonations/" + condonationRequestId + "/review"))
                {
                    req.Content = new StringContent(json, Encoding.UTF8, "application/json");
                    HttpResponseMessage resp = await CmsApiClientFactory.Instance.SendAsync(req).ConfigureAwait(false);
                    TempData[resp.IsSuccessStatusCode ? "StatusMessage" : "ErrorMessage"] = resp.IsSuccessStatusCode ? "Condonation updated." : "Condonation review failed.";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Review failed: " + ex.Message;
            }

            return RedirectToAction("Index", new { tab = "eligibility", academicYearId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ImportBiometricCsv(HttpPostedFileBase file, long? academicYearId)
        {
            if (file == null || file.ContentLength <= 0)
            {
                TempData["ErrorMessage"] = "Select a CSV file to upload.";
                return RedirectToAction("Index", new { tab = "biometric", academicYearId });
            }

            try
            {
                using (MultipartFormDataContent form = new MultipartFormDataContent())
                {
                    form.Add(new StreamContent(file.InputStream), "file", System.IO.Path.GetFileName(file.FileName));
                    HttpResponseMessage resp = await CmsApiClientFactory.Instance.PostAsync(AttendanceApi + "/biometric/import-csv", form).ConfigureAwait(false);
                    string body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                    ApiEnvelope<BiometricImportResultDto> env = JsonConvert.DeserializeObject<ApiEnvelope<BiometricImportResultDto>>(body);
                    if (resp.IsSuccessStatusCode && env != null && env.Success && env.Data != null)
                    {
                        TempData["StatusMessage"] = string.Format(CultureInfo.InvariantCulture, "Biometric import: {0} inserted, {1} debounced (<=60s).", env.Data.InsertedCount, env.Data.DebouncedCount);
                    }
                    else
                    {
                        TempData["ErrorMessage"] = env?.Error?.Detail ?? "Biometric import failed.";
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Biometric import failed: " + ex.Message;
            }

            return RedirectToAction("Index", new { tab = "biometric", academicYearId });
        }

        [HttpGet]
        public async Task<ActionResult> ExportMonthlyExcel(long academicYearId, int yearNumber, int monthNumber)
        {
            HttpResponseMessage resp = await CmsApiClientFactory.Instance
                .GetAsync(string.Format(CultureInfo.InvariantCulture, "{0}/monthly-register/export?academicYearId={1}&yearNumber={2}&monthNumber={3}", AttendanceApi, academicYearId, yearNumber, monthNumber))
                .ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                TempData["ErrorMessage"] = "Excel export failed.";
                return RedirectToAction("Index", new { tab = "biometric", academicYearId });
            }

            byte[] bytes = await resp.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", string.Format(CultureInfo.InvariantCulture, "cms-attendance-{0}-{1:00}.xlsx", yearNumber, monthNumber));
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
                throw new InvalidOperationException(envelope?.Error?.Detail ?? "API error.");
            }

            return envelope.Data;
        }
    }
}
