// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: MVC 5 BFF Auth & Users Admin Hub controller for users, RBAC roles, active sessions, and login history.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using CMS.Models.Auth;
using CMS.Models.Common;
using CMS.Web.Areas.Auth.Models;
using CMS.Web.Infrastructure;

namespace CMS.Web.Areas.Auth.Controllers
{
    [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR)]
    public class HomeController : Controller
    {
        [HttpGet]
        public async Task<ActionResult> Index(
            string tab = "users",
            string searchTerm = null,
            string roleCode = null,
            bool? isActive = null,
            int pageNumber = 1,
            int historyPageNumber = 1,
            long? editUserId = null)
        {
            string normalizedTab = NormalizeTab(tab);
            int safePage = pageNumber < 1 ? 1 : pageNumber;
            int safeHistoryPage = historyPageNumber < 1 ? 1 : historyPageNumber;

            AuthAdminHubViewModel model = new AuthAdminHubViewModel
            {
                ActiveTab = normalizedTab,
                SearchTerm = searchTerm != null ? searchTerm.Trim() : string.Empty,
                RoleCode = roleCode != null ? roleCode.Trim() : string.Empty,
                IsActiveFilter = isActive,
                PageNumber = safePage,
                HistoryPageNumber = safeHistoryPage,
                CurrentUserIsSuperAdmin = User != null && User.IsInRole(SecurityConstants.SUPER_ADMIN),
                StatusMessage = TempData["StatusMessage"] as string ?? string.Empty,
                ErrorMessage = TempData["ErrorMessage"] as string ?? string.Empty
            };

            string usersUrl = BuildUsersQueryUrl(model.SearchTerm, model.RoleCode, model.IsActiveFilter, safePage);
            string historyUrl = string.Format(
                CultureInfo.InvariantCulture,
                "api/v1/auth/login-history?pageNumber={0}&pageSize=25",
                safeHistoryPage);

            // Start all API calls synchronously before Task.WhenAll so HttpContext.Current is captured for every token lookup.
            Task<IEnumerable<MenuItemDto>> menuTask = AuthBffHelper.TryLoadSidebarMenuAsync();
            Task<ApiCallResult<PagedResult<UserSummaryDto>>> usersTask = AuthBffHelper.GetAsync<PagedResult<UserSummaryDto>>(usersUrl);
            Task<ApiCallResult<List<RoleSummaryDto>>> rolesTask = AuthBffHelper.GetAsync<List<RoleSummaryDto>>("api/v1/auth/roles");
            Task<ApiCallResult<List<UserSessionDto>>> sessionsTask = AuthBffHelper.GetAsync<List<UserSessionDto>>("api/v1/auth/sessions");
            Task<ApiCallResult<PagedResult<LoginHistoryDto>>> historyTask = AuthBffHelper.GetAsync<PagedResult<LoginHistoryDto>>(historyUrl);
            Task<ApiCallResult<UserSummaryDto>> editUserTask = editUserId.HasValue && editUserId.Value > 0
                ? AuthBffHelper.GetAsync<UserSummaryDto>("api/v1/auth/users/" + editUserId.Value.ToString(CultureInfo.InvariantCulture))
                : null;

            List<Task> allTasks = new List<Task> { menuTask, usersTask, rolesTask, sessionsTask, historyTask };
            if (editUserTask != null)
            {
                allTasks.Add(editUserTask);
            }

            await Task.WhenAll(allTasks);

            ViewBag.SidebarMenu = menuTask.Result;

            ApiCallResult<PagedResult<UserSummaryDto>> usersResult = usersTask.Result;
            ApiCallResult<List<RoleSummaryDto>> rolesResult = rolesTask.Result;
            ApiCallResult<List<UserSessionDto>> sessionsResult = sessionsTask.Result;
            ApiCallResult<PagedResult<LoginHistoryDto>> historyResult = historyTask.Result;

            model.Users = usersResult.Success && usersResult.Data != null
                ? usersResult.Data
                : new PagedResult<UserSummaryDto>();
            model.Roles = rolesResult.Success && rolesResult.Data != null
                ? rolesResult.Data
                : new List<RoleSummaryDto>();
            model.Sessions = sessionsResult.Success && sessionsResult.Data != null
                ? sessionsResult.Data
                : new List<UserSessionDto>();
            model.LoginHistory = historyResult.Success && historyResult.Data != null
                ? historyResult.Data
                : new PagedResult<LoginHistoryDto>();

            model.ApiConnected = usersResult.Success || rolesResult.Success || sessionsResult.Success;

            if (editUserTask != null && editUserTask.Result.Success && editUserTask.Result.Data != null)
            {
                UserSummaryDto target = editUserTask.Result.Data;
                model.UserForm = new UpsertUserFormModel
                {
                    UserId = target.UserId,
                    Username = target.Username,
                    Email = target.Email,
                    FullName = target.FullName,
                    DepartmentId = target.DepartmentId,
                    StudentId = target.StudentId,
                    FacultyId = target.FacultyId,
                    IsActive = target.IsActive,
                    MustChangePassword = target.MustChangePassword,
                    IsTwoFactorEnabled = target.IsTwoFactorEnabled,
                    RoleCodes = target.RoleCodes != null ? new List<string>(target.RoleCodes) : new List<string>()
                };
            }

            if (!model.ApiConnected && string.IsNullOrWhiteSpace(model.ErrorMessage))
            {
                model.ErrorMessage = !string.IsNullOrWhiteSpace(usersResult.ErrorMessage)
                    ? usersResult.ErrorMessage
                    : "Unable to load Auth workspace from CMS.Api.";
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SaveUser(UpsertUserFormModel form)
        {
            if (form == null)
            {
                TempData["ErrorMessage"] = "User payload is missing.";
                return RedirectToAction("Index", new { tab = "users" });
            }

            UpsertUserRequestDto request = new UpsertUserRequestDto
            {
                UserId = form.UserId.HasValue && form.UserId.Value > 0 ? form.UserId : null,
                Username = form.Username != null ? form.Username.Trim() : string.Empty,
                Email = form.Email != null ? form.Email.Trim() : string.Empty,
                FullName = form.FullName != null ? form.FullName.Trim() : string.Empty,
                InitialPassword = string.IsNullOrWhiteSpace(form.InitialPassword) ? null : form.InitialPassword,
                DepartmentId = form.DepartmentId,
                StudentId = form.StudentId,
                FacultyId = form.FacultyId,
                IsActive = form.IsActive,
                MustChangePassword = form.MustChangePassword,
                IsTwoFactorEnabled = form.IsTwoFactorEnabled,
                RoleCodes = form.RoleCodes != null ? form.RoleCodes : new List<string>()
            };

            ApiCallResult<long> result = await AuthBffHelper.PostAsync<long>("api/v1/auth/users", request);
            if (result.Success)
            {
                TempData["StatusMessage"] = request.UserId.HasValue
                    ? "User profile and role assignments updated (User ID " + result.Data.ToString(CultureInfo.InvariantCulture) + ")."
                    : "User created successfully (User ID " + result.Data.ToString(CultureInfo.InvariantCulture) + ").";
            }
            else
            {
                TempData["ErrorMessage"] = result.ErrorMessage;
            }

            return RedirectToAction("Index", new { tab = "users" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ToggleUserStatus(
            long userId,
            bool isActive,
            bool unlockAccount = false,
            string reason = null)
        {
            SetUserStatusRequestDto request = new SetUserStatusRequestDto
            {
                IsActive = isActive,
                UnlockAccount = unlockAccount,
                Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim()
            };

            string url = string.Format(
                CultureInfo.InvariantCulture,
                "api/v1/auth/users/{0}/status",
                userId);

            ApiCallResult<bool> result = await AuthBffHelper.PatchAsync<bool>(url, request);
            if (result.Success)
            {
                TempData["StatusMessage"] = unlockAccount
                    ? "Account unlocked and status updated."
                    : (isActive ? "User account activated." : "User account deactivated and active sessions revoked.");
            }
            else
            {
                TempData["ErrorMessage"] = result.ErrorMessage;
            }

            return RedirectToAction("Index", new { tab = "users" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ResetUserPassword(
            long userId,
            string newPassword,
            bool mustChangePassword = true,
            bool revokeExistingSessions = true)
        {
            AdminResetPasswordRequestDto request = new AdminResetPasswordRequestDto
            {
                NewPassword = newPassword ?? string.Empty,
                MustChangePassword = mustChangePassword,
                RevokeExistingSessions = revokeExistingSessions
            };

            string url = string.Format(
                CultureInfo.InvariantCulture,
                "api/v1/auth/users/{0}/reset-password",
                userId);

            ApiCallResult<AdminResetPasswordResponseDto> result =
                await AuthBffHelper.PostAsync<AdminResetPasswordResponseDto>(url, request);

            if (result.Success && result.Data != null)
            {
                TempData["StatusMessage"] = string.Format(
                    CultureInfo.InvariantCulture,
                    "Password reset for user #{0}. Revoked {1} active session(s).",
                    result.Data.UserId,
                    result.Data.RevokedSessionCount);
            }
            else
            {
                TempData["ErrorMessage"] = result.ErrorMessage;
            }

            return RedirectToAction("Index", new { tab = "users" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> RevokeSession(string sessionId)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                TempData["ErrorMessage"] = "Session identifier is required.";
                return RedirectToAction("Index", new { tab = "sessions" });
            }

            string trimmedId = sessionId.Trim();
            string url = "api/v1/auth/sessions/" + HttpUtility.UrlEncode(trimmedId);
            ApiCallResult<bool> result = await AuthBffHelper.DeleteAsync<bool>(url);

            if (result.Success)
            {
                string currentSessionId = AuthBffHelper.GetCurrentSessionId(User as ClaimsPrincipal);
                if (string.Equals(trimmedId, currentSessionId, StringComparison.Ordinal))
                {
                    InMemoryTokenVault.Shared.Remove(currentSessionId);
                    HttpContext.GetOwinContext().Authentication.SignOut(Startup.CookieAuthenticationType);
                    return RedirectToAction("Login", "Account", new { area = "Auth", reason = "loggedout" });
                }

                TempData["StatusMessage"] = "Selected session revoked.";
            }
            else
            {
                TempData["ErrorMessage"] = result.ErrorMessage;
            }

            return RedirectToAction("Index", new { tab = "sessions" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> RevokeAllSessions(bool keepCurrent = true)
        {
            string url = "api/v1/auth/sessions/revoke-all?keepCurrent=" + (keepCurrent ? "true" : "false");
            ApiCallResult<int> result = await AuthBffHelper.PostAsync<int>(url, null);

            if (result.Success)
            {
                if (!keepCurrent)
                {
                    string currentSessionId = AuthBffHelper.GetCurrentSessionId(User as ClaimsPrincipal);
                    if (!string.IsNullOrWhiteSpace(currentSessionId))
                    {
                        InMemoryTokenVault.Shared.Remove(currentSessionId);
                    }

                    HttpContext.GetOwinContext().Authentication.SignOut(Startup.CookieAuthenticationType);
                    return RedirectToAction("Login", "Account", new { area = "Auth", reason = "revoked" });
                }

                TempData["StatusMessage"] = string.Format(
                    CultureInfo.InvariantCulture,
                    "Revoked {0} other active session(s).",
                    result.Data);
            }
            else
            {
                TempData["ErrorMessage"] = result.ErrorMessage;
            }

            return RedirectToAction("Index", new { tab = "sessions" });
        }

        private static string NormalizeTab(string tab)
        {
            if (string.IsNullOrWhiteSpace(tab))
            {
                return "users";
            }

            switch (tab.Trim().ToLowerInvariant())
            {
                case "roles":
                case "sessions":
                case "history":
                    return tab.Trim().ToLowerInvariant();
                default:
                    return "users";
            }
        }

        private static string BuildUsersQueryUrl(string searchTerm, string roleCode, bool? isActive, int pageNumber)
        {
            List<string> queryParts = new List<string>
            {
                "pageNumber=" + pageNumber.ToString(CultureInfo.InvariantCulture),
                "pageSize=25"
            };

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                queryParts.Add("searchTerm=" + HttpUtility.UrlEncode(searchTerm));
            }

            if (!string.IsNullOrWhiteSpace(roleCode))
            {
                queryParts.Add("roleCode=" + HttpUtility.UrlEncode(roleCode));
            }

            if (isActive.HasValue)
            {
                queryParts.Add("isActive=" + (isActive.Value ? "true" : "false"));
            }

            return "api/v1/auth/users?" + string.Join("&", queryParts);
        }
    }
}
