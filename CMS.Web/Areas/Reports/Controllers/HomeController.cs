// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: Thin BFF MVC 5 controller for Module 14 Reports & Audit Log Viewer (FR-RPT-04).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using CMS.Models.Audit;
using CMS.Models.Auth;
using CMS.Models.Common;
using CMS.Web.Areas.Reports.Models;
using CMS.Web.Infrastructure;
using Newtonsoft.Json;

namespace CMS.Web.Areas.Reports.Controllers
{
    [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.EXAM_CONTROLLER + "," + SecurityConstants.ACCOUNTANT)]
    public class HomeController : Controller
    {
        [HttpGet]
        public async Task<ActionResult> Index(
            string moduleCode = null,
            string entityName = null,
            string auditAction = null,
            string fromUtc = null,
            string toUtc = null,
            string searchTerm = null,
            string correlationId = null,
            int pageNumber = 1,
            int pageSize = 25)
        {
            if (!User.IsInRole(SecurityConstants.SUPER_ADMIN)
                && !User.IsInRole(SecurityConstants.PRINCIPAL)
                && !User.IsInRole(SecurityConstants.REGISTRAR))
            {
                return RedirectToAction("Index", "Mis", new { area = "Reports" });
            }
            int safePage = pageNumber < 1 ? 1 : pageNumber;
            int safePageSize = NormalizePageSize(pageSize);

            AuditLogViewerViewModel model = new AuditLogViewerViewModel
            {
                ModuleCode = moduleCode != null ? moduleCode.Trim() : string.Empty,
                EntityName = entityName != null ? entityName.Trim() : string.Empty,
                Action = auditAction != null ? auditAction.Trim() : string.Empty,
                SearchTerm = searchTerm != null ? searchTerm.Trim() : string.Empty,
                CorrelationId = correlationId != null ? correlationId.Trim() : string.Empty,
                FromUtc = NormalizeDateInput(fromUtc),
                ToUtc = NormalizeDateInput(toUtc),
                PageNumber = safePage,
                PageSize = safePageSize
            };

            string validationError;
            string apiUrl = BuildAuditQueryUrl(model, out validationError);
            if (!string.IsNullOrWhiteSpace(validationError))
            {
                model.ErrorMessage = validationError;
                ViewBag.SidebarMenu = await TryLoadMenuAsync();
                return View(model);
            }

            Task<IEnumerable<MenuItemDto>> menuTask = TryLoadMenuAsync();
            Task<AuditFetchResult> logsTask = FetchAuditLogsAsync(apiUrl);

            await Task.WhenAll(menuTask, logsTask);

            ViewBag.SidebarMenu = menuTask.Result;
            AuditFetchResult fetchResult = logsTask.Result;
            model.ApiConnected = fetchResult.Success;
            model.Logs = fetchResult.Data ?? new PagedResult<AuditLogEntryDto>();
            if (!fetchResult.Success)
            {
                model.ErrorMessage = fetchResult.ErrorMessage;
            }

            return View(model);
        }

        private static string BuildAuditQueryUrl(AuditLogViewerViewModel model, out string validationError)
        {
            validationError = null;
            List<string> queryParts = new List<string>
            {
                "pageNumber=" + model.PageNumber.ToString(CultureInfo.InvariantCulture),
                "pageSize=" + model.PageSize.ToString(CultureInfo.InvariantCulture)
            };

            if (!string.IsNullOrWhiteSpace(model.ModuleCode))
            {
                queryParts.Add("moduleCode=" + HttpUtility.UrlEncode(model.ModuleCode));
            }

            if (!string.IsNullOrWhiteSpace(model.EntityName))
            {
                queryParts.Add("entityName=" + HttpUtility.UrlEncode(model.EntityName));
            }

            if (!string.IsNullOrWhiteSpace(model.Action))
            {
                queryParts.Add("action=" + HttpUtility.UrlEncode(model.Action));
            }

            if (!string.IsNullOrWhiteSpace(model.SearchTerm))
            {
                queryParts.Add("searchTerm=" + HttpUtility.UrlEncode(model.SearchTerm));
            }

            if (!string.IsNullOrWhiteSpace(model.CorrelationId))
            {
                queryParts.Add("correlationId=" + HttpUtility.UrlEncode(model.CorrelationId));
            }

            DateTimeOffset? parsedFrom = null;
            if (!string.IsNullOrWhiteSpace(model.FromUtc))
            {
                DateTimeOffset dto;
                if (TryParseDateOrTimestamp(model.FromUtc, false, out dto))
                {
                    parsedFrom = dto;
                    queryParts.Add("fromUtc=" + HttpUtility.UrlEncode(dto.ToString("O", CultureInfo.InvariantCulture)));
                }
                else
                {
                    validationError = "Invalid 'From' date format.";
                }
            }

            DateTimeOffset? parsedTo = null;
            if (!string.IsNullOrWhiteSpace(model.ToUtc))
            {
                DateTimeOffset dto;
                if (TryParseDateOrTimestamp(model.ToUtc, true, out dto))
                {
                    parsedTo = dto;
                    queryParts.Add("toUtc=" + HttpUtility.UrlEncode(dto.ToString("O", CultureInfo.InvariantCulture)));
                }
                else
                {
                    validationError = "Invalid 'To' date format.";
                }
            }

            if (parsedFrom.HasValue && parsedTo.HasValue && parsedTo.Value < parsedFrom.Value)
            {
                validationError = "'To' date must be on or after 'From' date.";
            }

            return "api/v1/audit/logs?" + string.Join("&", queryParts);
        }

        private static async Task<AuditFetchResult> FetchAuditLogsAsync(string relativeUrl)
        {
            try
            {
                using (HttpResponseMessage response = await CmsApiClientFactory.Instance.GetAsync(relativeUrl).ConfigureAwait(false))
                {
                    string body = response.Content != null
                        ? await response.Content.ReadAsStringAsync().ConfigureAwait(false)
                        : string.Empty;

                    ApiEnvelope<PagedResult<AuditLogEntryDto>> envelope = null;
                    if (!string.IsNullOrWhiteSpace(body))
                    {
                        try
                        {
                            envelope = JsonConvert.DeserializeObject<ApiEnvelope<PagedResult<AuditLogEntryDto>>>(body);
                        }
                        catch (JsonException)
                        {
                            envelope = null;
                        }
                    }

                    if (response.IsSuccessStatusCode && envelope != null && envelope.Success)
                    {
                        return new AuditFetchResult
                        {
                            Success = true,
                            Data = envelope.Data ?? new PagedResult<AuditLogEntryDto>()
                        };
                    }

                    string detail = envelope != null && envelope.Error != null && !string.IsNullOrWhiteSpace(envelope.Error.Detail)
                        ? envelope.Error.Detail
                        : (envelope != null && envelope.Error != null && !string.IsNullOrWhiteSpace(envelope.Error.Title)
                            ? envelope.Error.Title
                            : string.Format(
                                CultureInfo.InvariantCulture,
                                "Audit API returned HTTP {0} ({1}).",
                                (int)response.StatusCode,
                                response.ReasonPhrase));

                    return new AuditFetchResult
                    {
                        Success = false,
                        ErrorMessage = detail
                    };
                }
            }
            catch (HttpRequestException)
            {
                return new AuditFetchResult
                {
                    Success = false,
                    ErrorMessage = "CMS.Api is unreachable. Verify that the API service is running."
                };
            }
            catch (TaskCanceledException)
            {
                return new AuditFetchResult
                {
                    Success = false,
                    ErrorMessage = "Audit log search timed out."
                };
            }
            catch (Exception ex)
            {
                return new AuditFetchResult
                {
                    Success = false,
                    ErrorMessage = "Failed to load audit logs: " + ex.Message
                };
            }
        }

        private static async Task<IEnumerable<MenuItemDto>> TryLoadMenuAsync()
        {
            try
            {
                using (HttpResponseMessage response = await CmsApiClientFactory.Instance.GetAsync("api/v1/auth/me/menu").ConfigureAwait(false))
                {
                    if (!response.IsSuccessStatusCode || response.Content == null)
                    {
                        return null;
                    }

                    string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    ApiEnvelope<List<MenuItemDto>> envelope = JsonConvert.DeserializeObject<ApiEnvelope<List<MenuItemDto>>>(body);
                    return envelope != null && envelope.Success ? envelope.Data : null;
                }
            }
            catch
            {
                return null;
            }
        }

        private static int NormalizePageSize(int pageSize)
        {
            if (pageSize <= 0)
            {
                return 25;
            }

            return pageSize > 200 ? 200 : pageSize;
        }

        private static string NormalizeDateInput(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return string.Empty;
            }

            string trimmed = raw.Trim();
            DateTime dateOnly;
            if (DateTime.TryParseExact(trimmed, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dateOnly))
            {
                return dateOnly.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            }

            DateTimeOffset dto;
            if (DateTimeOffset.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out dto))
            {
                return dto.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            }

            return trimmed;
        }

        private static bool TryParseDateOrTimestamp(string raw, bool endOfDayIfDateOnly, out DateTimeOffset result)
        {
            DateTime dateOnly;
            if (DateTime.TryParseExact(raw.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dateOnly))
            {
                DateTime utcDate = DateTime.SpecifyKind(dateOnly.Date, DateTimeKind.Utc);
                if (endOfDayIfDateOnly)
                {
                    utcDate = utcDate.AddDays(1).AddTicks(-1);
                }

                result = new DateTimeOffset(utcDate, TimeSpan.Zero);
                return true;
            }

            return DateTimeOffset.TryParse(
                raw.Trim(),
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out result);
        }

        private sealed class AuditFetchResult
        {
            public bool Success { get; set; }

            public PagedResult<AuditLogEntryDto> Data { get; set; }

            public string ErrorMessage { get; set; } = string.Empty;
        }
    }
}
