// Author: Anushka
// Date: 2026-12-02
// Purpose: Thin BFF MVC 5 controller for Module 02 Master Data & Configuration delegating all calls to CMS.Api.

using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using CMS.Models.Common;
using CMS.Models.MasterData;
using CMS.Web.Areas.MasterData.Models;
using CMS.Web.Infrastructure;
using Newtonsoft.Json;

namespace CMS.Web.Areas.MasterData.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private const string ApiPrefix = "api/v1/master-data";

        [HttpGet]
        public async Task<ActionResult> Index(string tab = "years")
        {
            MasterDataWorkspaceViewModel model = new MasterDataWorkspaceViewModel
            {
                ActiveTab = string.IsNullOrWhiteSpace(tab) ? "years" : tab.Trim().ToLowerInvariant(),
                StatusMessage = TempData["StatusMessage"] as string ?? string.Empty,
                ErrorMessage = TempData["ErrorMessage"] as string ?? string.Empty,
                LastImportResult = TempData["LastImportResult"] as MasterBulkImportResultDto
            };

            try
            {
                Task<InstitutionProfileDto> instTask = GetApiAsync<InstitutionProfileDto>(ApiPrefix + "/institution");
                Task<List<AcademicYearDto>> yearsTask = GetApiAsync<List<AcademicYearDto>>(ApiPrefix + "/academic-years");
                Task<List<DepartmentDto>> deptsTask = GetApiAsync<List<DepartmentDto>>(ApiPrefix + "/departments");
                Task<List<ProgramDto>> progsTask = GetApiAsync<List<ProgramDto>>(ApiPrefix + "/programs");
                Task<List<CourseDto>> coursesTask = GetApiAsync<List<CourseDto>>(ApiPrefix + "/courses");
                Task<List<SectionDto>> sectionsTask = GetApiAsync<List<SectionDto>>(ApiPrefix + "/sections");
                Task<List<RegulationDto>> regsTask = GetApiAsync<List<RegulationDto>>(ApiPrefix + "/regulations");
                Task<List<FeeHeadDto>> feeHeadsTask = GetApiAsync<List<FeeHeadDto>>(ApiPrefix + "/fee-heads");
                Task<List<HolidayDto>> holidaysTask = GetApiAsync<List<HolidayDto>>(ApiPrefix + "/holidays");

                await Task.WhenAll(instTask, yearsTask, deptsTask, progsTask, coursesTask, sectionsTask, regsTask, feeHeadsTask, holidaysTask).ConfigureAwait(false);

                model.Institution = instTask.Result ?? new InstitutionProfileDto();
                model.AcademicYears = yearsTask.Result ?? new List<AcademicYearDto>();
                model.Departments = deptsTask.Result ?? new List<DepartmentDto>();
                model.Programs = progsTask.Result ?? new List<ProgramDto>();
                model.Courses = coursesTask.Result ?? new List<CourseDto>();
                model.Sections = sectionsTask.Result ?? new List<SectionDto>();
                model.Regulations = regsTask.Result ?? new List<RegulationDto>();
                model.FeeHeads = feeHeadsTask.Result ?? new List<FeeHeadDto>();
                model.Holidays = holidaysTask.Result ?? new List<HolidayDto>();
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
        public async Task<ActionResult> SaveAcademicYear(UpsertAcademicYearRequest request)
        {
            return await ExecutePostAsync(ApiPrefix + "/academic-years", request, "Academic year saved.", "years").ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> TransitionAcademicYearState(long academicYearId, UpdateAcademicYearStateRequest request)
        {
            return await ExecuteJsonAsync(new HttpMethod("PATCH"), $"{ApiPrefix}/academic-years/{academicYearId}/state", request, "Academic year lifecycle state updated.", "years").ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SaveDepartment(UpsertDepartmentRequest request)
        {
            return await ExecutePostAsync(ApiPrefix + "/departments", request, "Department saved.", "structure").ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SaveProgram(UpsertProgramRequest request)
        {
            return await ExecutePostAsync(ApiPrefix + "/programs", request, "Program saved.", "structure").ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SaveCourse(UpsertCourseRequest request)
        {
            return await ExecutePostAsync(ApiPrefix + "/courses", request, "Course saved.", "curriculum").ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SaveSection(UpsertSectionRequest request)
        {
            return await ExecutePostAsync(ApiPrefix + "/sections", request, "Section saved.", "curriculum").ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SaveRegulation(UpsertRegulationRequest request)
        {
            return await ExecutePostAsync(ApiPrefix + "/regulations", request, "Regulation saved.", "grading").ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SaveFeeHead(UpsertFeeHeadRequest request)
        {
            return await ExecutePostAsync(ApiPrefix + "/fee-heads", request, "Fee head saved.", "finance").ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SaveHoliday(UpsertHolidayRequest request)
        {
            return await ExecutePostAsync(ApiPrefix + "/holidays", request, "Holiday saved.", "finance").ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SaveInstitutionProfile(UpsertInstitutionProfileRequest request)
        {
            return await ExecuteJsonAsync(HttpMethod.Put, ApiPrefix + "/institution", request, "Institution profile updated.", "institution").ConfigureAwait(false);
        }

        [HttpGet]
        public async Task<ActionResult> DownloadTemplate(string entityType)
        {
            return await ProxyExcelFileAsync($"{ApiPrefix}/import/template/{HttpUtility.UrlEncode(entityType)}", $"cms-{entityType}-template.xlsx").ConfigureAwait(false);
        }

        [HttpGet]
        public async Task<ActionResult> ExportExcel(string entityType)
        {
            return await ProxyExcelFileAsync($"{ApiPrefix}/export/{HttpUtility.UrlEncode(entityType)}", $"cms-{entityType}-export.xlsx").ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> BulkImport(string entityType, HttpPostedFileBase file)
        {
            if (file == null || file.ContentLength <= 0)
            {
                TempData["ErrorMessage"] = "Please select an .xlsx workbook to upload.";
                return RedirectToAction("Index", new { tab = "institution" });
            }

            try
            {
                using (MemoryStream ms = new MemoryStream())
                {
                    await file.InputStream.CopyToAsync(ms).ConfigureAwait(false);
                    ByteArrayContent fileContent = new ByteArrayContent(ms.ToArray());
                    fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");

                    using (MultipartFormDataContent form = new MultipartFormDataContent())
                    {
                        form.Add(fileContent, "file", Path.GetFileName(file.FileName));
                        HttpResponseMessage response = await CmsApiClientFactory.Instance
                            .PostAsync($"{ApiPrefix}/import/{HttpUtility.UrlEncode(entityType)}", form)
                            .ConfigureAwait(false);
                        string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                        ApiEnvelope<MasterBulkImportResultDto> envelope = JsonConvert.DeserializeObject<ApiEnvelope<MasterBulkImportResultDto>>(body);

                        if (response.IsSuccessStatusCode && envelope != null && envelope.Success && envelope.Data != null)
                        {
                            TempData["LastImportResult"] = envelope.Data;
                            TempData["StatusMessage"] = $"Import complete: {envelope.Data.ImportedCount} imported, {envelope.Data.ErrorCount} errors.";
                        }
                        else
                        {
                            TempData["ErrorMessage"] = ExtractErrorMessage(envelope?.Error, response);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Bulk import failed: " + ex.Message;
            }

            return RedirectToAction("Index", new { tab = "institution" });
        }

        private async Task<ActionResult> ExecutePostAsync(string url, object payload, string successMessage, string tab)
        {
            return await ExecuteJsonAsync(HttpMethod.Post, url, payload, successMessage, tab).ConfigureAwait(false);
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

        private async Task<ActionResult> ProxyExcelFileAsync(string url, string fallbackFileName)
        {
            HttpResponseMessage response = await CmsApiClientFactory.Instance.GetAsync(url).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                TempData["ErrorMessage"] = $"Export failed with status {(int)response.StatusCode}.";
                return RedirectToAction("Index", new { tab = "institution" });
            }

            byte[] bytes = await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fallbackFileName);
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
