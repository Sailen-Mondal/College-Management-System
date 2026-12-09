// Author: Anushka
// Date: 2026-12-03
// Purpose: Thin MVC 5 BFF controller for Module 09 Fees and Finance delegating to CMS.Api.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web.Mvc;
using CMS.Models.Common;
using CMS.Models.Fees;
using CMS.Models.MasterData;
using CMS.Web.Areas.Fees.Models;
using CMS.Web.Infrastructure;
using Newtonsoft.Json;

namespace CMS.Web.Areas.Fees.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private const string FeesApi = "api/v1/fees";
        private const string MasterApi = "api/v1/master-data";

        [HttpGet]
        public async Task<ActionResult> Index(string tab = "demands")
        {
            FeeWorkspaceViewModel model = new FeeWorkspaceViewModel
            {
                ActiveTab = string.IsNullOrWhiteSpace(tab) ? "demands" : tab.Trim().ToLowerInvariant(),
                StatusMessage = TempData["StatusMessage"] as string ?? string.Empty,
                ErrorMessage = TempData["ErrorMessage"] as string ?? string.Empty
            };

            try
            {
                Task<List<AcademicYearDto>> yearsTask = TryGetApiAsync<List<AcademicYearDto>>(MasterApi + "/academic-years");
                Task<List<ProgramDto>> progsTask = TryGetApiAsync<List<ProgramDto>>(MasterApi + "/programs?activeOnly=true");
                Task<List<FeeStructureDto>> structTask = TryGetApiAsync<List<FeeStructureDto>>(FeesApi + "/structures");
                Task<List<StudentFeeDemandDto>> demandsTask = GetApiAsync<List<StudentFeeDemandDto>>(FeesApi + "/demands");
                Task<List<FeePaymentDto>> payTask = GetApiAsync<List<FeePaymentDto>>(FeesApi + "/payments");
                Task<List<FeeConcessionDto>> concTask = TryGetApiAsync<List<FeeConcessionDto>>(FeesApi + "/concessions");
                Task<List<FeeRefundDto>> refundsTask = TryGetApiAsync<List<FeeRefundDto>>(FeesApi + "/refunds");

                await Task.WhenAll(yearsTask, progsTask, structTask, demandsTask, payTask, concTask, refundsTask).ConfigureAwait(false);

                model.AcademicYears = yearsTask.Result ?? new List<AcademicYearDto>();
                model.Programs = progsTask.Result ?? new List<ProgramDto>();
                model.Structures = structTask.Result ?? new List<FeeStructureDto>();
                model.Demands = demandsTask.Result ?? new List<StudentFeeDemandDto>();
                model.Payments = payTask.Result ?? new List<FeePaymentDto>();
                model.Concessions = concTask.Result ?? new List<FeeConcessionDto>();
                model.Refunds = refundsTask.Result ?? new List<FeeRefundDto>();
                model.ApiConnected = true;
            }
            catch (Exception ex)
            {
                model.ApiConnected = false;
                if (string.IsNullOrWhiteSpace(model.ErrorMessage))
                {
                    model.ErrorMessage = "Fees API error: " + ex.Message;
                }
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SaveStructure(UpsertFeeStructureRequest request)
        {
            await PostActionAsync(FeesApi + "/structures", request, "Fee structure saved.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "structures" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> GenerateDemands(GenerateTermDemandsRequest request)
        {
            await PostActionAsync(FeesApi + "/demands/generate", request, "Term demands generated.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "demands" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SendDueReminders(long? academicYearId)
        {
            string url = FeesApi + "/demands/send-reminders" + (academicYearId.HasValue ? "?academicYearId=" + academicYearId.Value.ToString(CultureInfo.InvariantCulture) : string.Empty);
            await PostActionAsync(url, new { }, "Overdue fee reminder notifications queued.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "demands" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> RecordPayment(RecordFeePaymentRequest request)
        {
            await PostActionAsync(FeesApi + "/payments", request, "Fee payment recorded and receipt issued.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "payments" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> UpdateChequeStatus(long paymentId, string clearanceStatus)
        {
            await PostActionAsync(FeesApi + "/payments/" + paymentId + "/cheque-status", new UpdateChequeStatusRequest { ClearanceStatus = clearanceStatus }, "Cheque clearance updated.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "payments" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ApplyConcession(CreateConcessionRequest request)
        {
            await PostActionAsync(FeesApi + "/concessions", request, "Fee concession application submitted.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "concessions" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ReviewConcession(long concessionId, string status)
        {
            await PostActionAsync(FeesApi + "/concessions/" + concessionId + "/review", new ReviewConcessionRequest { Status = status }, "Concession decision saved.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "concessions" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> CreateRefund(CreateRefundRequest request)
        {
            await PostActionAsync(FeesApi + "/refunds", request, "Fee refund request initiated.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "refunds" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ReviewRefund(long refundId, string status)
        {
            await PostActionAsync(FeesApi + "/refunds/" + refundId + "/review", new ReviewConcessionRequest { Status = status }, "Refund decision saved.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "refunds" });
        }

        [HttpGet]
        public async Task<ActionResult> DownloadReceiptPdf(long paymentId)
        {
            HttpResponseMessage resp = await CmsApiClientFactory.Instance.GetAsync(FeesApi + "/payments/" + paymentId + "/receipt").ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                TempData["ErrorMessage"] = "Receipt download failed.";
                return RedirectToAction("Index", new { tab = "payments" });
            }
            byte[] bytes = await resp.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
            return File(bytes, "application/pdf", string.Format(CultureInfo.InvariantCulture, "cms-fee-receipt-{0}.pdf", paymentId));
        }

        [HttpGet]
        public async Task<ActionResult> ExportOutstandingExcel()
        {
            HttpResponseMessage resp = await CmsApiClientFactory.Instance.GetAsync(FeesApi + "/export/outstanding").ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                TempData["ErrorMessage"] = "Outstanding Excel export failed.";
                return RedirectToAction("Index");
            }
            byte[] bytes = await resp.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "cms-fees-outstanding.xlsx");
        }

        [HttpGet]
        public async Task<ActionResult> ExportTallyXml()
        {
            HttpResponseMessage resp = await CmsApiClientFactory.Instance.GetAsync(FeesApi + "/export/tally-xml").ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                TempData["ErrorMessage"] = "Tally XML export failed.";
                return RedirectToAction("Index");
            }
            byte[] bytes = await resp.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
            return File(bytes, "application/xml", "cms-tally-vouchers.xml");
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
    }
}
