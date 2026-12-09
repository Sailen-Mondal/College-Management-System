// Author: Anushka
// Date: 2026-12-03
// Purpose: Thin MVC 5 BFF controller for Module 10 Library delegating API operations to CMS.Api.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using CMS.Models.Common;
using CMS.Models.Library;
using CMS.Web.Areas.Library.Models;
using CMS.Web.Infrastructure;
using Newtonsoft.Json;

namespace CMS.Web.Areas.Library.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private const string LibraryApi = "api/v1/library";

        [HttpGet]
        public async Task<ActionResult> Index(string tab = "opac", string searchTerm = "")
        {
            LibraryWorkspaceViewModel model = new LibraryWorkspaceViewModel
            {
                ActiveTab = string.IsNullOrWhiteSpace(tab) ? "opac" : tab.Trim().ToLowerInvariant(),
                SearchTerm = searchTerm ?? string.Empty,
                StatusMessage = TempData["StatusMessage"] as string ?? string.Empty,
                ErrorMessage = TempData["ErrorMessage"] as string ?? string.Empty,
                CanManageLibrary = IsLibraryManager()
            };

            try
            {
                string q = string.IsNullOrWhiteSpace(searchTerm) ? string.Empty : "&searchTerm=" + HttpUtility.UrlEncode(searchTerm.Trim());
                Task<List<BookCatalogDto>> booksTask = GetApiAsync<List<BookCatalogDto>>(LibraryApi + "/books?activeOnly=true" + q);
                Task<List<BookCopyDto>> copiesTask = GetApiAsync<List<BookCopyDto>>(LibraryApi + "/copies");
                Task<List<BorrowingPolicyDto>> policiesTask = GetApiAsync<List<BorrowingPolicyDto>>(LibraryApi + "/policies");
                Task<List<LibraryMemberDto>> membersTask = TryGetApiAsync<List<LibraryMemberDto>>(LibraryApi + "/members");
                Task<List<BookLoanDto>> loansTask = TryGetApiAsync<List<BookLoanDto>>(LibraryApi + "/loans");
                Task<List<BookReservationDto>> resTask = TryGetApiAsync<List<BookReservationDto>>(LibraryApi + "/reservations");
                Task<List<LibraryFineDto>> finesTask = TryGetApiAsync<List<LibraryFineDto>>(LibraryApi + "/fines");

                await Task.WhenAll(booksTask, copiesTask, policiesTask, membersTask, loansTask, resTask, finesTask).ConfigureAwait(false);

                model.Books = booksTask.Result ?? new List<BookCatalogDto>();
                model.Copies = copiesTask.Result ?? new List<BookCopyDto>();
                model.Policies = policiesTask.Result ?? new List<BorrowingPolicyDto>();
                model.Members = membersTask.Result ?? new List<LibraryMemberDto>();
                model.Loans = loansTask.Result ?? new List<BookLoanDto>();
                model.Reservations = resTask.Result ?? new List<BookReservationDto>();
                model.Fines = finesTask.Result ?? new List<LibraryFineDto>();
                model.ApiConnected = true;
            }
            catch (Exception ex)
            {
                model.ApiConnected = false;
                if (string.IsNullOrWhiteSpace(model.ErrorMessage))
                {
                    model.ErrorMessage = "Library API error: " + ex.Message;
                }
            }

            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.LIBRARIAN)]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SaveBook(UpsertBookRequest request)
        {
            await PostActionAsync(LibraryApi + "/books", request, "Book catalogue entry saved.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "opac" });
        }

        [HttpPost]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.LIBRARIAN)]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SaveCopy(UpsertBookCopyRequest request)
        {
            await PostActionAsync(LibraryApi + "/copies", request, "Physical book copy saved.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "opac" });
        }

        [HttpPost]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.LIBRARIAN)]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SaveMember(UpsertLibraryMemberRequest request)
        {
            await PostActionAsync(LibraryApi + "/members", request, "Library member profile saved.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "opac" });
        }

        [HttpPost]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.LIBRARIAN)]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SavePolicy(UpsertBorrowingPolicyRequest request)
        {
            await PostActionAsync(LibraryApi + "/policies", request, "Borrowing policy updated.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "opac" });
        }

        [HttpPost]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.LIBRARIAN)]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> IssueLoan(IssueBookRequest request)
        {
            await PostActionAsync(LibraryApi + "/loans/issue", request, "Book issued successfully.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "circulation" });
        }

        [HttpPost]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.LIBRARIAN)]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ReturnLoan(long loanId, bool isLost = false)
        {
            await PostActionAsync(LibraryApi + "/loans/" + loanId + "/return", new ReturnBookRequest { IsLost = isLost }, "Loan return processed.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "circulation" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> RenewLoan(long loanId)
        {
            await PostActionAsync(LibraryApi + "/loans/" + loanId + "/renew", new { }, "Loan renewed successfully.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "circulation" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ReserveBook(CreateReservationRequest request)
        {
            await PostActionAsync(LibraryApi + "/reservations", request, "Book reservation created.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "reservations" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> CancelReservation(long reservationId)
        {
            await PostActionAsync(LibraryApi + "/reservations/" + reservationId + "/cancel", new { }, "Reservation cancelled.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "reservations" });
        }

        [HttpPost]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.LIBRARIAN)]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> UpdateFineStatus(long fineId, string fineStatus, string waiveReason)
        {
            await PostActionAsync(
                LibraryApi + "/fines/" + fineId + "/status",
                new UpdateLibraryFineStatusRequest { FineStatus = fineStatus, WaiveReason = waiveReason },
                "Fine status updated.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "fines" });
        }

        private bool IsLibraryManager()
        {
            return User != null && User.Identity != null && User.Identity.IsAuthenticated
                && (User.IsInRole(SecurityConstants.SUPER_ADMIN)
                    || User.IsInRole(SecurityConstants.PRINCIPAL)
                    || User.IsInRole(SecurityConstants.REGISTRAR)
                    || User.IsInRole(SecurityConstants.LIBRARIAN));
        }

        [HttpGet]
        public async Task<ActionResult> ExportCatalogueExcel(string searchTerm = "")
        {
            string url = LibraryApi + "/books/export" + (string.IsNullOrWhiteSpace(searchTerm) ? string.Empty : "?searchTerm=" + HttpUtility.UrlEncode(searchTerm.Trim()));
            HttpResponseMessage resp = await CmsApiClientFactory.Instance.GetAsync(url).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                TempData["ErrorMessage"] = "Catalogue Excel export failed.";
                return RedirectToAction("Index", new { tab = "opac" });
            }

            byte[] bytes = await resp.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "cms-library-catalogue.xlsx");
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
