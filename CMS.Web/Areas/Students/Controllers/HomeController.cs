// Author: Anushka
// Date: 2026-12-03
// Purpose: Thin MVC 5 BFF controller for Module 04 Student Information System delegating to CMS.Api.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using CMS.Models.Common;
using CMS.Models.MasterData;
using CMS.Models.Students;
using CMS.Web.Areas.Students.Models;
using CMS.Web.Infrastructure;
using Newtonsoft.Json;

namespace CMS.Web.Areas.Students.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private const string StudentsApi = "api/v1/students";
        private const string MasterApi = "api/v1/master-data";

        [HttpGet]
        public async Task<ActionResult> Index(string tab = "directory", string searchTerm = "", long? studentId = null)
        {
            StudentsWorkspaceViewModel model = new StudentsWorkspaceViewModel
            {
                ActiveTab = string.IsNullOrWhiteSpace(tab) ? "directory" : tab.Trim().ToLowerInvariant(),
                SearchTerm = searchTerm ?? string.Empty,
                SelectedStudentId = studentId,
                StatusMessage = TempData["StatusMessage"] as string ?? string.Empty,
                ErrorMessage = TempData["ErrorMessage"] as string ?? string.Empty
            };

            try
            {
                string q = string.IsNullOrWhiteSpace(searchTerm) ? string.Empty : "?searchTerm=" + HttpUtility.UrlEncode(searchTerm.Trim());
                Task<List<AcademicYearDto>> yearsTask = TryGetApiAsync<List<AcademicYearDto>>(MasterApi + "/academic-years");
                Task<List<ProgramDto>> progsTask = TryGetApiAsync<List<ProgramDto>>(MasterApi + "/programs?activeOnly=true");
                Task<List<StudentProfileDto>> studentsTask = GetApiAsync<List<StudentProfileDto>>(StudentsApi + q);
                Task<List<CertificateRecordDto>> certsTask = TryGetApiAsync<List<CertificateRecordDto>>(StudentsApi + "/certificates");

                await Task.WhenAll(yearsTask, progsTask, studentsTask, certsTask).ConfigureAwait(false);

                model.AcademicYears = yearsTask.Result ?? new List<AcademicYearDto>();
                model.Programs = progsTask.Result ?? new List<ProgramDto>();
                model.Students = studentsTask.Result ?? new List<StudentProfileDto>();
                model.Certificates = certsTask.Result ?? new List<CertificateRecordDto>();

                long? targetId = model.SelectedStudentId ?? (model.Students.Count > 0 ? (long?)model.Students[0].StudentId : null);
                if (targetId.HasValue)
                {
                    model.SelectedStudentId = targetId.Value;
                    model.SelectedStudent360 = await TryGetSingleAsync<Student360Dto>(StudentsApi + "/" + targetId.Value + "/360").ConfigureAwait(false);
                }

                model.ApiConnected = true;
            }
            catch (Exception ex)
            {
                model.ApiConnected = false;
                if (string.IsNullOrWhiteSpace(model.ErrorMessage))
                {
                    model.ErrorMessage = "SIS API error: " + ex.Message;
                }
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SaveStudent(UpsertStudentRequest request)
        {
            await PostActionAsync(StudentsApi, request, "Student SIS record saved.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "directory" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> BulkPromote(BulkPromoteStudentsRequest request)
        {
            await PostActionAsync(StudentsApi + "/promote", request, "Semester promotion rule executed.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "promotion" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> IssueCertificate(IssueCertificateRequest request)
        {
            try
            {
                string json = JsonConvert.SerializeObject(request);
                using (HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Post, StudentsApi + "/certificates/issue"))
                {
                    req.Content = new StringContent(json, Encoding.UTF8, "application/json");
                    HttpResponseMessage resp = await CmsApiClientFactory.Instance.SendAsync(req).ConfigureAwait(false);
                    if (resp.IsSuccessStatusCode)
                    {
                        byte[] pdfBytes = await resp.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                        return File(pdfBytes, "application/pdf", string.Format(CultureInfo.InvariantCulture, "cms-{0}-{1}.pdf", request.CertificateType, request.StudentId));
                    }
                    TempData["ErrorMessage"] = "Certificate issue failed.";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Certificate issue error: " + ex.Message;
            }

            return RedirectToAction("Index", new { tab = "certificates", studentId = request.StudentId });
        }

        [HttpGet]
        public async Task<ActionResult> ExportStudentsExcel(string searchTerm = "")
        {
            string url = StudentsApi + "/export" + (string.IsNullOrWhiteSpace(searchTerm) ? string.Empty : "?searchTerm=" + HttpUtility.UrlEncode(searchTerm.Trim()));
            HttpResponseMessage resp = await CmsApiClientFactory.Instance.GetAsync(url).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                TempData["ErrorMessage"] = "Students Excel export failed.";
                return RedirectToAction("Index");
            }

            byte[] bytes = await resp.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "cms-students-directory.xlsx");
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
