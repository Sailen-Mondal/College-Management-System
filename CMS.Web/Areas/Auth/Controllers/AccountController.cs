// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: MVC 5 BFF AccountController handling login, 2FA OTP verification, password reset/change, and OWIN logout.

using System;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using CMS.Models.Auth;
using CMS.Web.Areas.Auth.Models;
using CMS.Web.Infrastructure;

namespace CMS.Web.Areas.Auth.Controllers
{
    public class AccountController : Controller
    {
        [HttpGet]
        [AllowAnonymous]
        public ActionResult Login(string returnUrl = null, string reason = null)
        {
            LoginViewModel model = new LoginViewModel
            {
                ReturnUrl = returnUrl ?? string.Empty,
                InfoMessage = ResolveReasonMessage(reason) ?? (TempData["StatusMessage"] as string) ?? string.Empty
            };

            return View(model);
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Login(LoginViewModel model)
        {
            if (model == null)
            {
                model = new LoginViewModel();
            }

            if (!ModelState.IsValid)
            {
                model.Password = string.Empty;
                return View(model);
            }

            LoginRequestDto request = new LoginRequestDto
            {
                UsernameOrEmail = model.UsernameOrEmail != null ? model.UsernameOrEmail.Trim() : string.Empty,
                Password = model.Password ?? string.Empty,
                DeviceInfo = BuildDeviceInfo()
            };

            ApiCallResult<AuthSessionResponseDto> result =
                await AuthBffHelper.PostAsync<AuthSessionResponseDto>("api/v1/auth/login", request);

            if (!result.Success || result.Data == null)
            {
                model.Password = string.Empty;
                model.ErrorMessage = result.ErrorMessage;
                AuthBffHelper.ApplyErrorsToModelState(ModelState, result);
                return View(model);
            }

            AuthSessionResponseDto session = result.Data;
            if (session.RequiresTwoFactor)
            {
                TempData["TwoFactorChallengeId"] = session.ChallengeId ?? string.Empty;
                TempData["TwoFactorUsername"] = !string.IsNullOrWhiteSpace(session.Username)
                    ? session.Username
                    : request.UsernameOrEmail;
                TempData["TwoFactorReturnUrl"] = model.ReturnUrl ?? string.Empty;
                TempData["TwoFactorDevOtpPreview"] = session.DevOtpPreview ?? string.Empty;
                return RedirectToAction("VerifyOtp");
            }

            AuthBffHelper.SignInSession(HttpContext, session);

            if (session.RequiresPasswordChange)
            {
                return RedirectToAction("ChangePassword", new { forced = true, returnUrl = model.ReturnUrl });
            }

            return RedirectToLocal(model.ReturnUrl, session.RoleCodes);
        }

        [HttpGet]
        [AllowAnonymous]
        public ActionResult VerifyOtp()
        {
            string challengeId = TempData["TwoFactorChallengeId"] as string;
            if (string.IsNullOrWhiteSpace(challengeId))
            {
                TempData["StatusMessage"] = "Please sign in to initiate two-factor verification.";
                return RedirectToAction("Login");
            }

            VerifyOtpViewModel model = new VerifyOtpViewModel
            {
                ChallengeId = challengeId,
                Username = TempData["TwoFactorUsername"] as string ?? string.Empty,
                ReturnUrl = TempData["TwoFactorReturnUrl"] as string ?? string.Empty,
                DevOtpPreview = TempData["TwoFactorDevOtpPreview"] as string ?? string.Empty
            };

            return View(model);
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> VerifyOtp(VerifyOtpViewModel model)
        {
            if (model == null)
            {
                model = new VerifyOtpViewModel();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            VerifyTwoFactorRequestDto request = new VerifyTwoFactorRequestDto
            {
                ChallengeId = model.ChallengeId != null ? model.ChallengeId.Trim() : string.Empty,
                OtpCode = model.OtpCode != null ? model.OtpCode.Trim() : string.Empty,
                DeviceInfo = BuildDeviceInfo()
            };

            ApiCallResult<AuthSessionResponseDto> result =
                await AuthBffHelper.PostAsync<AuthSessionResponseDto>("api/v1/auth/verify-otp", request);

            if (!result.Success || result.Data == null)
            {
                model.OtpCode = string.Empty;
                model.ErrorMessage = result.ErrorMessage;
                AuthBffHelper.ApplyErrorsToModelState(ModelState, result);
                return View(model);
            }

            AuthBffHelper.SignInSession(HttpContext, result.Data);

            if (result.Data.RequiresPasswordChange)
            {
                return RedirectToAction("ChangePassword", new { forced = true, returnUrl = model.ReturnUrl });
            }

            return RedirectToLocal(model.ReturnUrl, result.Data.RoleCodes);
        }

        [HttpGet]
        [AllowAnonymous]
        public ActionResult ForgotPassword()
        {
            return View(new ForgotPasswordViewModel());
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (model == null)
            {
                model = new ForgotPasswordViewModel();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            ForgotPasswordRequestDto request = new ForgotPasswordRequestDto
            {
                UsernameOrEmail = model.UsernameOrEmail != null ? model.UsernameOrEmail.Trim() : string.Empty
            };

            ApiCallResult<ForgotPasswordResponseDto> result =
                await AuthBffHelper.PostAsync<ForgotPasswordResponseDto>("api/v1/auth/forgot-password", request);

            if (!result.Success)
            {
                model.ErrorMessage = result.ErrorMessage;
                AuthBffHelper.ApplyErrorsToModelState(ModelState, result);
                return View(model);
            }

            TempData["ResetUsernameOrEmail"] = request.UsernameOrEmail;
            TempData["ResetStatusMessage"] = result.Data != null && !string.IsNullOrWhiteSpace(result.Data.Message)
                ? result.Data.Message
                : "If a matching active account exists, a password reset OTP has been dispatched.";
            TempData["ResetDevOtpPreview"] = result.Data != null ? (result.Data.DevOtpPreview ?? string.Empty) : string.Empty;

            return RedirectToAction("ResetPassword");
        }

        [HttpGet]
        [AllowAnonymous]
        public ActionResult ResetPassword(string usernameOrEmail = null)
        {
            ResetPasswordViewModel model = new ResetPasswordViewModel
            {
                UsernameOrEmail = !string.IsNullOrWhiteSpace(usernameOrEmail)
                    ? usernameOrEmail.Trim()
                    : (TempData["ResetUsernameOrEmail"] as string ?? string.Empty),
                StatusMessage = TempData["ResetStatusMessage"] as string ?? string.Empty,
                DevOtpPreview = TempData["ResetDevOtpPreview"] as string ?? string.Empty
            };

            return View(model);
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (model == null)
            {
                model = new ResetPasswordViewModel();
            }

            if (!ModelState.IsValid)
            {
                model.NewPassword = string.Empty;
                model.ConfirmPassword = string.Empty;
                return View(model);
            }

            ResetPasswordRequestDto request = new ResetPasswordRequestDto
            {
                UsernameOrEmail = model.UsernameOrEmail != null ? model.UsernameOrEmail.Trim() : string.Empty,
                OtpCode = model.OtpCode != null ? model.OtpCode.Trim() : string.Empty,
                NewPassword = model.NewPassword ?? string.Empty,
                ConfirmPassword = model.ConfirmPassword ?? string.Empty
            };

            ApiCallResult<bool> result =
                await AuthBffHelper.PostAsync<bool>("api/v1/auth/reset-password", request);

            if (!result.Success)
            {
                model.NewPassword = string.Empty;
                model.ConfirmPassword = string.Empty;
                model.ErrorMessage = result.ErrorMessage;
                AuthBffHelper.ApplyErrorsToModelState(ModelState, result);
                return View(model);
            }

            TempData["StatusMessage"] = "Password reset completed. Sign in using your new password.";
            return RedirectToAction("Login");
        }

        [HttpGet]
        [Authorize]
        public ActionResult ChangePassword(bool forced = false, string returnUrl = null)
        {
            ChangePasswordViewModel model = new ChangePasswordViewModel
            {
                IsForcedChange = forced,
                ReturnUrl = returnUrl ?? string.Empty,
                StatusMessage = TempData["StatusMessage"] as string ?? string.Empty
            };

            return View(model);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (model == null)
            {
                model = new ChangePasswordViewModel();
            }

            if (!ModelState.IsValid)
            {
                ClearChangePasswordSecrets(model);
                return View(model);
            }

            ChangePasswordRequestDto request = new ChangePasswordRequestDto
            {
                CurrentPassword = model.CurrentPassword ?? string.Empty,
                NewPassword = model.NewPassword ?? string.Empty,
                ConfirmPassword = model.ConfirmPassword ?? string.Empty
            };

            ApiCallResult<bool> result =
                await AuthBffHelper.PostAsync<bool>("api/v1/auth/change-password", request);

            if (!result.Success)
            {
                ClearChangePasswordSecrets(model);
                model.ErrorMessage = result.ErrorMessage;
                AuthBffHelper.ApplyErrorsToModelState(ModelState, result);
                return View(model);
            }

            AuthBffHelper.ClearMustChangePasswordClaim(HttpContext);

            if (model.IsForcedChange)
            {
                return RedirectToLocal(model.ReturnUrl);
            }

            TempData["StatusMessage"] = "Your password has been changed successfully.";
            return RedirectToAction("ChangePassword");
        }

        [HttpPost]
        [AllowAnonymous]
        [ActionName("Logout")]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> LogoutPost()
        {
            return await PerformLogoutAsync();
        }

        [HttpGet]
        [AllowAnonymous]
        [ActionName("Logout")]
        public async Task<ActionResult> Logout()
        {
            return await PerformLogoutAsync();
        }

        private async Task<ActionResult> PerformLogoutAsync()
        {
            string sessionId = AuthBffHelper.GetCurrentSessionId(User as ClaimsPrincipal);

            if (User != null && User.Identity != null && User.Identity.IsAuthenticated && !string.IsNullOrWhiteSpace(sessionId))
            {
                try
                {
                    await AuthBffHelper.PostAsync<bool>(
                        "api/v1/auth/logout",
                        new LogoutRequestDto { SessionId = sessionId });
                }
                catch
                {
                    // Always finish local sign-out even if CMS.Api is unreachable.
                }

                InMemoryTokenVault.Shared.Remove(sessionId);
            }

            HttpContext.GetOwinContext().Authentication.SignOut(Startup.CookieAuthenticationType);
            return RedirectToAction("Login", "Account", new { area = "Auth", reason = "loggedout" });
        }

        private ActionResult RedirectToLocal(string returnUrl, System.Collections.Generic.IEnumerable<string> roleCodes = null)
        {
            bool isStudentOrParentOnly = IsStudentOrParentOnlyUser(roleCodes);

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                if (!(!isStudentOrParentOnly && IsPortalPath(returnUrl)))
                {
                    return Redirect(returnUrl);
                }
            }

            if (isStudentOrParentOnly)
            {
                return RedirectToAction("Index", "Home", new { area = "Portal" });
            }

            return RedirectToAction("Index", "Home", new { area = string.Empty });
        }

        private bool IsStudentOrParentOnlyUser(System.Collections.Generic.IEnumerable<string> roleCodes)
        {
            bool hasStudentOrParent = false;
            bool hasStaffRole = false;

            if (roleCodes != null)
            {
                foreach (string role in roleCodes)
                {
                    if (string.Equals(role, CMS.Models.Common.SecurityConstants.STUDENT, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(role, CMS.Models.Common.SecurityConstants.PARENT, StringComparison.OrdinalIgnoreCase))
                    {
                        hasStudentOrParent = true;
                    }
                    else if (!string.IsNullOrWhiteSpace(role))
                    {
                        hasStaffRole = true;
                    }
                }

                return hasStudentOrParent && !hasStaffRole;
            }

            if (User == null || User.Identity == null || !User.Identity.IsAuthenticated)
            {
                return false;
            }

            hasStudentOrParent = User.IsInRole(CMS.Models.Common.SecurityConstants.STUDENT)
                || User.IsInRole(CMS.Models.Common.SecurityConstants.PARENT);
            hasStaffRole = User.IsInRole(CMS.Models.Common.SecurityConstants.SUPER_ADMIN)
                || User.IsInRole(CMS.Models.Common.SecurityConstants.PRINCIPAL)
                || User.IsInRole(CMS.Models.Common.SecurityConstants.REGISTRAR)
                || User.IsInRole(CMS.Models.Common.SecurityConstants.HOD)
                || User.IsInRole(CMS.Models.Common.SecurityConstants.FACULTY)
                || User.IsInRole(CMS.Models.Common.SecurityConstants.EXAM_CONTROLLER)
                || User.IsInRole(CMS.Models.Common.SecurityConstants.ACCOUNTANT)
                || User.IsInRole(CMS.Models.Common.SecurityConstants.LIBRARIAN)
                || User.IsInRole(CMS.Models.Common.SecurityConstants.WARDEN);

            return hasStudentOrParent && !hasStaffRole;
        }

        private static bool IsPortalPath(string returnUrl)
        {
            if (string.IsNullOrWhiteSpace(returnUrl))
            {
                return false;
            }

            string trimmed = returnUrl.Trim();
            if (trimmed.StartsWith("~/", StringComparison.Ordinal))
            {
                trimmed = trimmed.Substring(1);
            }

            return trimmed.Equals("/Portal", StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith("/Portal/", StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith("/Portal?", StringComparison.OrdinalIgnoreCase);
        }

        private string BuildDeviceInfo()
        {
            if (Request == null || string.IsNullOrWhiteSpace(Request.UserAgent))
            {
                return "CMS.Web Browser";
            }

            string ua = Request.UserAgent.Trim();
            return ua.Length <= 200 ? ua : ua.Substring(0, 200);
        }

        private static string ResolveReasonMessage(string reason)
        {
            if (string.Equals(reason, "timeout", StringComparison.OrdinalIgnoreCase))
            {
                return "Your session expired due to inactivity. Please sign in again.";
            }

            if (string.Equals(reason, "loggedout", StringComparison.OrdinalIgnoreCase))
            {
                return "You have been signed out cleanly.";
            }

            if (string.Equals(reason, "revoked", StringComparison.OrdinalIgnoreCase))
            {
                return "All active sessions were revoked. Sign in again to continue.";
            }

            return null;
        }

        private static void ClearChangePasswordSecrets(ChangePasswordViewModel model)
        {
            model.CurrentPassword = string.Empty;
            model.NewPassword = string.Empty;
            model.ConfirmPassword = string.Empty;
        }
    }
}
