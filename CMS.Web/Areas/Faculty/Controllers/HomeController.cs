// Author: Anushka
// Date: 2026-12-02
// Purpose: Thin BFF MVC 5 controller for Module 05 Faculty & Staff Management delegating all calls to CMS.Api.

using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web.Mvc;
using CMS.Models.Common;
using CMS.Models.Faculty;
using CMS.Models.MasterData;
using CMS.Web.Areas.Faculty.Models;
using CMS.Web.Infrastructure;
using Newtonsoft.Json;

namespace CMS.Web.Areas.Faculty.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private const string FacultyApiPrefix = "api/v1/faculty";
        private const string MasterApiPrefix = "api/v1/master-data";

        [HttpGet]
        public async Task<ActionResult> Index(
            string tab = "profiles",
            long? departmentId = null,
            long? academicYearId = null,
            long? facultyId = null,
            int? year = null,
            int? month = null)
        {
            int effectiveYear = year.HasValue && year.Value >= 2000 && year.Value <= 2100 ? year.Value : DateTime.UtcNow.Year;
            int effectiveMonth = month.HasValue && month.Value >= 1 && month.Value <= 12 ? month.Value : DateTime.UtcNow.Month;

            FacultyWorkspaceViewModel model = new FacultyWorkspaceViewModel
            {
                ActiveTab = string.IsNullOrWhiteSpace(tab) ? "profiles" : tab.Trim().ToLowerInvariant(),
                SelectedDepartmentId = departmentId,
                SelectedAcademicYearId = academicYearId,
                SelectedFacultyId = facultyId,
                PayrollYear = effectiveYear,
                PayrollMonth = effectiveMonth,
                StatusMessage = TempData["StatusMessage"] as string ?? string.Empty,
                ErrorMessage = TempData["ErrorMessage"] as string ?? string.Empty
            };

            try
            {
                Task<List<DepartmentDto>> deptsTask = GetApiAsync<List<DepartmentDto>>(MasterApiPrefix + "/departments?activeOnly=true");
                Task<List<AcademicYearDto>> yearsTask = GetApiAsync<List<AcademicYearDto>>(MasterApiPrefix + "/academic-years");
                Task<List<CourseDto>> coursesTask = GetApiAsync<List<CourseDto>>(MasterApiPrefix + "/courses?activeOnly=true");
                Task<List<SectionDto>> sectionsTask = GetApiAsync<List<SectionDto>>(MasterApiPrefix + "/sections?activeOnly=true");
                Task<List<FacultyDirectoryItemDto>> dirTask = GetApiAsync<List<FacultyDirectoryItemDto>>(BuildQuery(FacultyApiPrefix + "/directory", ("departmentId", departmentId)));
                Task<List<LeaveTypeDto>> leaveTypesTask = GetApiAsync<List<LeaveTypeDto>>(FacultyApiPrefix + "/leave-types?activeOnly=true");

                await Task.WhenAll(deptsTask, yearsTask, coursesTask, sectionsTask, dirTask, leaveTypesTask).ConfigureAwait(false);

                model.Departments = deptsTask.Result ?? new List<DepartmentDto>();
                model.AcademicYears = yearsTask.Result ?? new List<AcademicYearDto>();
                model.Courses = coursesTask.Result ?? new List<CourseDto>();
                model.Sections = sectionsTask.Result ?? new List<SectionDto>();
                model.Directory = dirTask.Result ?? new List<FacultyDirectoryItemDto>();
                model.LeaveTypes = leaveTypesTask.Result ?? new List<LeaveTypeDto>();

                Task<List<FacultyProfileDto>> profilesTask = TryGetApiAsync<List<FacultyProfileDto>>(BuildQuery(FacultyApiPrefix + "/profiles", ("departmentId", departmentId)));
                Task<List<SubjectAllocationDto>> allocTask = TryGetApiAsync<List<SubjectAllocationDto>>(BuildQuery(FacultyApiPrefix + "/allocations", ("departmentId", departmentId), ("academicYearId", academicYearId), ("facultyId", facultyId)));
                Task<List<LeaveBalanceDto>> balancesTask = TryGetApiAsync<List<LeaveBalanceDto>>(BuildQuery(FacultyApiPrefix + "/leave-balances", ("departmentId", departmentId), ("academicYearId", academicYearId), ("facultyId", facultyId)));
                Task<List<FacultyLeaveRequestDto>> leavesTask = TryGetApiAsync<List<FacultyLeaveRequestDto>>(BuildQuery(FacultyApiPrefix + "/leaves", ("departmentId", departmentId), ("academicYearId", academicYearId), ("facultyId", facultyId)));
                Task<List<FacultyWorkloadItemDto>> workloadTask = TryGetApiAsync<List<FacultyWorkloadItemDto>>(BuildQuery(FacultyApiPrefix + "/workload", ("departmentId", departmentId), ("academicYearId", academicYearId), ("facultyId", facultyId)));
                Task<List<FacultyPayrollMonthlyDto>> payrollTask = TryGetApiAsync<List<FacultyPayrollMonthlyDto>>(BuildQuery(FacultyApiPrefix + "/payroll/summary", ("year", effectiveYear), ("month", effectiveMonth), ("departmentId", departmentId)));
                Task<List<FacultyFeedbackSummaryDto>> feedbackTask = TryGetApiAsync<List<FacultyFeedbackSummaryDto>>(BuildQuery(FacultyApiPrefix + "/feedback/summary", ("departmentId", departmentId), ("academicYearId", academicYearId), ("facultyId", facultyId)));

                await Task.WhenAll(profilesTask, allocTask, balancesTask, leavesTask, workloadTask, payrollTask, feedbackTask).ConfigureAwait(false);

                model.Profiles = profilesTask.Result ?? new List<FacultyProfileDto>();
                model.Allocations = allocTask.Result ?? new List<SubjectAllocationDto>();
                model.LeaveBalances = balancesTask.Result ?? new List<LeaveBalanceDto>();
                model.LeaveRequests = leavesTask.Result ?? new List<FacultyLeaveRequestDto>();
                model.WorkloadItems = workloadTask.Result ?? new List<FacultyWorkloadItemDto>();
                model.PayrollRows = payrollTask.Result ?? new List<FacultyPayrollMonthlyDto>();
                model.FeedbackSummaries = feedbackTask.Result ?? new List<FacultyFeedbackSummaryDto>();

                if (facultyId.HasValue && facultyId.Value > 0)
                {
                    model.FeedbackComments = await TryGetApiAsync<List<FacultyFeedbackCommentDto>>(
                        BuildQuery($"{FacultyApiPrefix}/feedback/{facultyId.Value}/comments", ("academicYearId", academicYearId)))
                        .ConfigureAwait(false) ?? new List<FacultyFeedbackCommentDto>();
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
        public async Task<ActionResult> SaveProfile(UpsertFacultyProfileRequest request)
        {
            return await ExecuteJsonAsync(HttpMethod.Post, FacultyApiPrefix + "/profiles", request, "Faculty profile saved.", "profiles").ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SaveAllocation(UpsertSubjectAllocationRequest request)
        {
            return await ExecuteJsonAsync(HttpMethod.Post, FacultyApiPrefix + "/allocations", request, "Subject allocation saved.", "allocations").ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ToggleAllocation(long subjectAllocationId, bool isActive)
        {
            return await ExecuteJsonAsync(
                new HttpMethod("PATCH"),
                $"{FacultyApiPrefix}/allocations/{subjectAllocationId}/status",
                new UpdateAllocationStatusRequest { IsActive = isActive },
                isActive ? "Allocation activated." : "Allocation deactivated.",
                "allocations").ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SaveLeaveBalance(UpsertLeaveBalanceRequest request)
        {
            return await ExecuteJsonAsync(HttpMethod.Post, FacultyApiPrefix + "/leave-balances", request, "Leave balance updated.", "leaves").ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ApplyLeave(ApplyFacultyLeaveRequest request)
        {
            return await ExecuteJsonAsync(HttpMethod.Post, FacultyApiPrefix + "/leaves", request, "Leave request submitted.", "leaves").ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ReviewLeave(long leaveRequestId, ReviewFacultyLeaveRequest request)
        {
            return await ExecuteJsonAsync(
                new HttpMethod("PATCH"),
                $"{FacultyApiPrefix}/leaves/{leaveRequestId}/review",
                request,
                $"Leave request updated to {request?.NewStatus}.",
                "leaves").ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> CancelLeave(long leaveRequestId, string reviewerRemarks)
        {
            return await ExecuteJsonAsync(
                HttpMethod.Post,
                $"{FacultyApiPrefix}/leaves/{leaveRequestId}/cancel",
                new ReviewFacultyLeaveRequest { NewStatus = "Cancelled", ReviewerRemarks = reviewerRemarks },
                "Leave request cancelled.",
                "leaves").ConfigureAwait(false);
        }

        [HttpGet]
        public async Task<ActionResult> ExportPayroll(int year, int month, long? departmentId = null)
        {
            string url = BuildQuery(FacultyApiPrefix + "/payroll/export", ("year", year), ("month", month), ("departmentId", departmentId));
            HttpResponseMessage response = await CmsApiClientFactory.Instance.GetAsync(url).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                TempData["ErrorMessage"] = $"Payroll export failed with status {(int)response.StatusCode}.";
                return RedirectToAction("Index", new { tab = "payroll", year, month, departmentId });
            }

            byte[] bytes = await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"cms-faculty-payroll-{year:0000}-{month:00}.xlsx");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SubmitFeedback(SubmitFacultyFeedbackRequest request)
        {
            return await ExecuteJsonAsync(HttpMethod.Post, FacultyApiPrefix + "/feedback", request, "Anonymous feedback recorded.", "feedback").ConfigureAwait(false);
        }

        private async Task<ActionResult> ExecuteJsonAsync(HttpMethod method, string url, object payload, string successMessage, string tab)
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

            return RedirectToAction("Index", new { tab });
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
                    queryParts.Add(Uri.EscapeDataString(key) + "=" + Uri.EscapeDataString(Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture)));
                }
            }

            return queryParts.Count == 0 ? basePath : basePath + "?" + string.Join("&", queryParts);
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
    }
}
