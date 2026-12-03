// Author: Anushka
// Date: 2026-12-03
// Purpose: Thin MVC 5 BFF controller for Module 14 MIS Dashboards, NAAC exports, and DPDP compliance workbench.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web.Mvc;
using CMS.Models.Common;
using CMS.Models.Reports;
using CMS.Web.Areas.Reports.Models;
using CMS.Web.Infrastructure;
using Newtonsoft.Json;

namespace CMS.Web.Areas.Reports.Controllers
{
    [Authorize]
    public class MisController : Controller
    {
        private const string ReportsApi = "api/v1/reports";

        [HttpGet]
        public async Task<ActionResult> Index()
        {
            MisAndDpdpViewModel model = new MisAndDpdpViewModel
            {
                StatusMessage = TempData["StatusMessage"] as string ?? string.Empty,
                ErrorMessage = TempData["ErrorMessage"] as string ?? string.Empty
            };

            try
            {
                Task<ExecutiveKpiSummaryDto> kpiTask = GetApiAsync<ExecutiveKpiSummaryDto>(ReportsApi + "/kpis");
                Task<List<NaacProgramProfileDto>> naacTask = GetApiAsync<List<NaacProgramProfileDto>>(ReportsApi + "/naac");
                Task<List<DpdpConsentRecordDto>> consentTask = GetApiAsync<List<DpdpConsentRecordDto>>(ReportsApi + "/dpdp/consents");
                Task<List<DpdpErasureRequestDto>> erasureTask = TryGetApiAsync<List<DpdpErasureRequestDto>>(ReportsApi + "/dpdp/erasures");

                await Task.WhenAll(kpiTask, naacTask, consentTask, erasureTask).ConfigureAwait(false);

                model.Kpis = kpiTask.Result ?? new ExecutiveKpiSummaryDto();
                model.NaacPrograms = naacTask.Result ?? new List<NaacProgramProfileDto>();
                model.Consents = consentTask.Result ?? new List<DpdpConsentRecordDto>();
                model.Erasures = erasureTask.Result ?? new List<DpdpErasureRequestDto>();
                model.ApiConnected = true;
            }
            catch (Exception ex)
            {
                model.ApiConnected = false;
                if (string.IsNullOrWhiteSpace(model.ErrorMessage))
                {
                    model.ErrorMessage = "Reports MIS API error: " + ex.Message;
                }
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> RecordConsent(RecordDpdpConsentRequest request)
        {
            await PostActionAsync(ReportsApi + "/dpdp/consents", request, "DPDP consent recorded.").ConfigureAwait(false);
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ExecuteErasure(ExecuteDpdpErasureRequest request)
        {
            await PostActionAsync(ReportsApi + "/dpdp/erasure", request, "DPDP Two-Tier PII Erasure executed.").ConfigureAwait(false);
            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<ActionResult> ExportNaacExcel()
        {
            HttpResponseMessage resp = await CmsApiClientFactory.Instance.GetAsync(ReportsApi + "/naac/export-excel").ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                TempData["ErrorMessage"] = "NAAC Excel export failed.";
                return RedirectToAction("Index");
            }
            return File(await resp.Content.ReadAsByteArrayAsync().ConfigureAwait(false), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "cms-naac-summary.xlsx");
        }

        [HttpGet]
        public async Task<ActionResult> ExportNaacPdf()
        {
            HttpResponseMessage resp = await CmsApiClientFactory.Instance.GetAsync(ReportsApi + "/naac/export-pdf").ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                TempData["ErrorMessage"] = "NAAC PDF export failed.";
                return RedirectToAction("Index");
            }
            return File(await resp.Content.ReadAsByteArrayAsync().ConfigureAwait(false), "application/pdf", "cms-naac-summary.pdf");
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
                    TempData[resp.IsSuccessStatusCode ? "StatusMessage" : "ErrorMessage"] = resp.IsSuccessStatusCode ? successText : "Action failed.";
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
    }
}
