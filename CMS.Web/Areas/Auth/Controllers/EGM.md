# CMS.Web/Areas/Auth/Controllers

## Overview
Thin ASP.NET MVC 5 BFF controllers for Module 01 (Auth, RBAC, and Session Management). Separates unauthenticated/self-service credential flows (`AccountController`) from privileged user, role, session, and login-history administration (`HomeController`).

## Interface
- `AccountController.cs:AccountController` - Anonymous-capable MVC `Controller` handling credential authentication, 2FA, password recovery, and logout:
  - `Login(string returnUrl = null, string reason = null)` (`[HttpGet, AllowAnonymous]`) and `Login(LoginViewModel model)` (`[HttpPost, AllowAnonymous, ValidateAntiForgeryToken]`)
  - `VerifyOtp()` (`[HttpGet, AllowAnonymous]`) and `VerifyOtp(VerifyOtpViewModel model)` (`[HttpPost, AllowAnonymous, ValidateAntiForgeryToken]`)
  - `ForgotPassword()` (`[HttpGet, AllowAnonymous]`) and `ForgotPassword(ForgotPasswordViewModel model)` (`[HttpPost, AllowAnonymous, ValidateAntiForgeryToken]`)
  - `ResetPassword(string usernameOrEmail = null)` (`[HttpGet, AllowAnonymous]`) and `ResetPassword(ResetPasswordViewModel model)` (`[HttpPost, AllowAnonymous, ValidateAntiForgeryToken]`)
  - `ChangePassword(bool forced = false, string returnUrl = null)` (`[HttpGet, Authorize]`) and `ChangePassword(ChangePasswordViewModel model)` (`[HttpPost, Authorize, ValidateAntiForgeryToken]`)
  - `LogoutPost()` (`[HttpPost, AllowAnonymous, ActionName("Logout"), ValidateAntiForgeryToken]`) and `Logout()` (`[HttpGet, AllowAnonymous, ActionName("Logout")]`)
- `HomeController.cs:HomeController` - `[Authorize(Roles = "SUPER_ADMIN,PRINCIPAL,REGISTRAR")]` admin hub controller:
  - `Index(string tab = "users", string searchTerm = null, string roleCode = null, bool? isActive = null, int pageNumber = 1, int historyPageNumber = 1, long? editUserId = null)` (`[HttpGet]`)
  - `SaveUser(UpsertUserFormModel form)` (`[HttpPost, ValidateAntiForgeryToken]`)
  - `ToggleUserStatus(long userId, bool isActive, bool unlockAccount = false, string reason = null)` (`[HttpPost, ValidateAntiForgeryToken]`)
  - `ResetUserPassword(long userId, string newPassword, bool mustChangePassword = true, bool revokeExistingSessions = true)` (`[HttpPost, ValidateAntiForgeryToken]`)
  - `RevokeSession(string sessionId)` (`[HttpPost, ValidateAntiForgeryToken]`)
  - `RevokeAllSessions(bool keepCurrent = true)` (`[HttpPost, ValidateAntiForgeryToken]`)

## Invariants
- `AccountController` clears secret fields (`Password`, `OtpCode`, `CurrentPassword`, `NewPassword`, `ConfirmPassword`) on validation or API failure before re-rendering views, enforces `Url.IsLocalUrl` on `returnUrl`, and requires `TempData["TwoFactorChallengeId"]` for `GET VerifyOtp`.
- `AccountController.RedirectToLocal` routes `STUDENT`/`PARENT`-only users to `Portal/Home/Index` and staff users to root `Home/Index` when no local `returnUrl` is given.
- `HomeController` restricts all actions to `SUPER_ADMIN`, `PRINCIPAL`, or `REGISTRAR`, clamps page indices to `>= 1`, and starts parallel API `Task`s synchronously before `Task.WhenAll` so `HttpContext.Current` is captured for JWT lookup.
- Revoking the current session or all sessions with `keepCurrent == false` signs out the local OWIN cookie and removes the session from `InMemoryTokenVault.Shared`.

## Side Effects
- Calls `api/v1/auth/*` endpoints via `AuthBffHelper` (`login`, `verify-otp`, `forgot-password`, `reset-password`, `change-password`, `logout`, `me/menu`, `users`, `roles`, `sessions`, `login-history`).
- Mutates `InMemoryTokenVault.Shared`, OWIN authentication cookies, `ModelState`, `ViewBag.SidebarMenu`, and `TempData`.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
