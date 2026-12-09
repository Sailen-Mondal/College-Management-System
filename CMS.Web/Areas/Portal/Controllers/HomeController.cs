// Author: Anushka
// Date: 2026-12-03
// Purpose: Thin MVC 5 BFF controller for Module 13 Student and Parent Portal delegating to CMS.Api.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web.Mvc;
using CMS.Models.Attendance;
using CMS.Models.Common;
using CMS.Models.Fees;
using CMS.Models.Portal;
using CMS.Models.Students;
using CMS.Web.Areas.Portal.Models;
using CMS.Web.Infrastructure;
using Newtonsoft.Json;

namespace CMS.Web.Areas.Portal.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private const string PortalApi = "api/v1/portal";

        [HttpGet]
        public async Task<ActionResult> Index(long? studentId = null)
        {
            PortalWorkspaceViewModel model = new PortalWorkspaceViewModel
            {
                SelectedStudentId = studentId,
                StatusMessage = TempData["StatusMessage"] as string ?? string.Empty,
                ErrorMessage = TempData["ErrorMessage"] as string ?? string.Empty
            };

            try
            {
                string url = PortalApi + "/dashboard" + (studentId.HasValue ? "?studentId=" + studentId.Value : string.Empty);
                model.Dashboard = await GetApiAsync<StudentPortalDashboardDto>(url).ConfigureAwait(false) ?? new StudentPortalDashboardDto();
                model.SelectedStudentId = model.Dashboard.Student != null ? model.Dashboard.Student.StudentId : studentId;
                if (model.SelectedStudentId.HasValue && model.SelectedStudentId.Value > 0)
                {
                    try
                    {
                        model.SubjectAttendance = await GetApiAsync<List<StudentSubjectAttendanceDto>>("api/v1/attendance/percentages?studentId=" + model.SelectedStudentId.Value).ConfigureAwait(false) ?? new List<StudentSubjectAttendanceDto>();
                    }
                    catch
                    {
                        model.SubjectAttendance = new List<StudentSubjectAttendanceDto>();
                    }
                }
                model.ApiConnected = true;
            }
            catch (Exception ex)
            {
                model.ApiConnected = false;
                if (string.IsNullOrWhiteSpace(model.ErrorMessage))
                {
                    model.ErrorMessage = "Portal API error: " + ex.Message;
                }
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SubmitProfileUpdate(SubmitProfileUpdateRequest request)
        {
            try
            {
                string json = JsonConvert.SerializeObject(request);
                using (HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Post, PortalApi + "/profile-requests"))
                {
                    req.Content = new StringContent(json, Encoding.UTF8, "application/json");
                    HttpResponseMessage resp = await CmsApiClientFactory.Instance.SendAsync(req).ConfigureAwait(false);
                    TempData[resp.IsSuccessStatusCode ? "StatusMessage" : "ErrorMessage"] = resp.IsSuccessStatusCode ? "Profile update request submitted for Registrar approval." : "Failed to submit profile update request.";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "API error: " + ex.Message;
            }

            return RedirectToAction("Index", new { studentId = request.StudentId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> DownloadBonafide(long studentId)
        {
            string json = JsonConvert.SerializeObject(new IssueCertificateRequest { StudentId = studentId, CertificateType = "Bonafide", Purpose = "Student Portal Download" });
            using (HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Post, "api/v1/students/certificates/issue"))
            {
                req.Content = new StringContent(json, Encoding.UTF8, "application/json");
                HttpResponseMessage resp = await CmsApiClientFactory.Instance.SendAsync(req).ConfigureAwait(false);
                if (!resp.IsSuccessStatusCode)
                {
                    TempData["ErrorMessage"] = "Unable to generate Bonafide PDF.";
                    return RedirectToAction("Index", new { studentId });
                }
                return File(await resp.Content.ReadAsByteArrayAsync().ConfigureAwait(false), "application/pdf", string.Format(CultureInfo.InvariantCulture, "cms-bonafide-{0}.pdf", studentId));
            }
        }

        [HttpGet]
        public async Task<ActionResult> DownloadFeeReceipt(long paymentId, long? studentId = null)
        {
            return await ProxyPdfAsync(
                string.Format(CultureInfo.InvariantCulture, "api/v1/fees/payments/{0}/receipt", paymentId),
                string.Format(CultureInfo.InvariantCulture, "cms-fee-receipt-{0}.pdf", paymentId),
                "Unable to download Fee Receipt PDF.",
                studentId).ConfigureAwait(false);
        }

        [HttpGet]
        public async Task<ActionResult> DownloadHallTicket(long examCycleId, long studentId)
        {
            return await ProxyPdfAsync(
                string.Format(CultureInfo.InvariantCulture, "api/v1/exams/hall-tickets/{0}/{1}/pdf", examCycleId, studentId),
                string.Format(CultureInfo.InvariantCulture, "cms-hall-ticket-{0}-{1}.pdf", examCycleId, studentId),
                "Unable to download Hall Ticket PDF.",
                studentId).ConfigureAwait(false);
        }

        [HttpGet]
        public async Task<ActionResult> DownloadGradeCard(long examCycleId, long studentId)
        {
            return await ProxyPdfAsync(
                string.Format(CultureInfo.InvariantCulture, "api/v1/exams/results/{0}/{1}/pdf", examCycleId, studentId),
                string.Format(CultureInfo.InvariantCulture, "cms-grade-card-{0}-{1}.pdf", examCycleId, studentId),
                "Unable to download Grade Card PDF.",
                studentId).ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> PayDemandOnline(long studentId, long demandId, decimal amountInr)
        {
            try
            {
                string stamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
                RecordFeePaymentRequest payload = new RecordFeePaymentRequest
                {
                    DemandId = demandId,
                    AmountInr = amountInr,
                    PaymentMode = "Online",
                    GatewayOrderId = "RZP-ORD-" + stamp,
                    GatewayPaymentId = "RZP-PAY-" + stamp,
                    Remarks = "Online UPI payment via Student Portal"
                };

                string json = JsonConvert.SerializeObject(payload);
                using (HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Post, "api/v1/fees/payments"))
                {
                    req.Content = new StringContent(json, Encoding.UTF8, "application/json");
                    HttpResponseMessage resp = await CmsApiClientFactory.Instance.SendAsync(req).ConfigureAwait(false);
                    TempData[resp.IsSuccessStatusCode ? "StatusMessage" : "ErrorMessage"] = resp.IsSuccessStatusCode
                        ? string.Format(CultureInfo.InvariantCulture, "Online payment of {0:N2} INR recorded. Receipt PDF is ready below.", amountInr)
                        : "Unable to complete online payment (verify permissions or demand balance).";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Payment error: " + ex.Message;
            }

            return RedirectToAction("Index", new { studentId });
        }

        private async Task<ActionResult> ProxyPdfAsync(string apiPath, string fileName, string errorText, long? studentId)
        {
            try
            {
                HttpResponseMessage resp = await CmsApiClientFactory.Instance.GetAsync(apiPath).ConfigureAwait(false);
                if (!resp.IsSuccessStatusCode)
                {
                    TempData["ErrorMessage"] = errorText;
                    return RedirectToAction("Index", new { studentId });
                }

                byte[] bytes = await resp.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                return File(bytes, "application/pdf", fileName);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = errorText + " (" + ex.Message + ")";
                return RedirectToAction("Index", new { studentId });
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
    }
}
