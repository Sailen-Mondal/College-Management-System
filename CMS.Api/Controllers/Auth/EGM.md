# Auth Controllers

## Overview
Authentication, 2FA OTP verification, JWT refresh-token rotation, password lifecycle, session management, RBAC menu retrieval, and administrative user/role management controllers and FluentValidation validators under `api/v1/auth`.

## Interface
- `[AuthController.cs:AuthController]` - `[ApiController]`, `[Route("api/v1/auth")]`; constructor `AuthController(IAuthService authService, ICurrentUserContext currentUser, IServiceProvider serviceProvider)`.
- `[AuthController.cs:Login]` - `[AllowAnonymous]`, `[HttpPost("login")]`; authenticates user credentials and initiates optional 2FA challenge.
- `[AuthController.cs:VerifyOtp]` - `[AllowAnonymous]`, `[HttpPost("verify-otp")]`; verifies 2FA OTP and issues tokens.
- `[AuthController.cs:Refresh]` - `[AllowAnonymous]`, `[HttpPost("refresh")]`; rotates refresh token and issues a new JWT pair.
- `[AuthController.cs:Logout]` - `[Authorize]`, `[HttpPost("logout")]`; logs out current session or revokes a specified session.
- `[AuthController.cs:ForgotPassword]` - `[AllowAnonymous]`, `[HttpPost("forgot-password")]`; initiates password reset OTP flow.
- `[AuthController.cs:ResetPassword]` - `[AllowAnonymous]`, `[HttpPost("reset-password")]`; completes password reset using OTP.
- `[AuthController.cs:ChangePassword]` - `[Authorize]`, `[HttpPost("change-password")]`; changes the authenticated user's password.
- `[AuthController.cs:GetMyMenu]` - `[Authorize]`, `[HttpGet("me/menu")]`; returns RBAC navigation menu for the current user.
- `[AuthController.cs:GetSessions]` - `[Authorize]`, `[HttpGet("sessions")]`; lists active sessions for the current user.
- `[AuthController.cs:RevokeSession]` - `[Authorize]`, `[HttpDelete("sessions/{sessionId}")]`; revokes a specific session.
- `[AuthController.cs:RevokeAllSessions]` - `[Authorize]`, `[HttpPost("sessions/revoke-all")]`; revokes all user sessions with optional `keepCurrent`.
- `[AuthController.cs:GetLoginHistory]` - `[Authorize]`, `[HttpGet("login-history")]`; returns paginated login audit records.
- `[UsersController.cs:UsersController]` - `[ApiController]`, `[Authorize(Policy = "RequireUserManager")]`, `[Route("api/v1/auth")]`; constructor `UsersController(IAuthService authService, ICurrentUserContext currentUser, IServiceProvider serviceProvider)`.
- `[UsersController.cs:ListUsers]` - `[HttpGet("users")]`; lists users with filters.
- `[UsersController.cs:GetUser]` - `[HttpGet("users/{id:long}")]`; fetches a user by ID.
- `[UsersController.cs:UpsertUser]` - `[HttpPost("users")]`; creates or updates a user and assigned roles.
- `[UsersController.cs:SetUserStatus]` - `[HttpPatch("users/{id:long}/status")]`; activates or deactivates a user.
- `[UsersController.cs:AdminResetPassword]` - `[HttpPost("users/{id:long}/reset-password")]`; resets a user's password as an administrator.
- `[UsersController.cs:ListRoles]` - `[HttpGet("roles")]`; lists available system roles.
- `[AuthValidators.cs:LoginRequestValidator]` - `AbstractValidator<LoginRequestDto>`.
- `[AuthValidators.cs:VerifyTwoFactorRequestValidator]` - `AbstractValidator<VerifyTwoFactorRequestDto>`.
- `[AuthValidators.cs:RefreshTokenRequestValidator]` - `AbstractValidator<RefreshTokenRequestDto>`.
- `[AuthValidators.cs:ForgotPasswordRequestValidator]` - `AbstractValidator<ForgotPasswordRequestDto>`.
- `[AuthValidators.cs:ResetPasswordRequestValidator]` - `AbstractValidator<ResetPasswordRequestDto>`.
- `[AuthValidators.cs:ChangePasswordRequestValidator]` - `AbstractValidator<ChangePasswordRequestDto>`.
- `[AuthValidators.cs:UpsertUserRequestValidator]` - `AbstractValidator<UpsertUserRequestDto>`.
- `[AuthValidators.cs:SetUserStatusRequestValidator]` - `AbstractValidator<SetUserStatusRequestDto>`.
- `[AuthValidators.cs:AdminResetPasswordRequestValidator]` - `AbstractValidator<AdminResetPasswordRequestDto>`.

## Invariants
- Both controller constructors guard `authService`, `currentUser`, and `serviceProvider` with `ArgumentNullException.ThrowIfNull`.
- `AuthController` authenticated actions (`Logout`, `ChangePassword`, `GetMyMenu`, `GetSessions`, `RevokeSession`, `RevokeAllSessions`, `GetLoginHistory`) verify `_currentUser.IsAuthenticated && _currentUser.UserId.HasValue`, returning HTTP 401 Unauthorized when absent.
- `AuthController.Logout` compares `request?.SessionId` against `User.FindFirstValue(SecurityConstants.OwinSessionIdClaim)`; if targeting another session, delegates to `RevokeSessionAsync` with `IsUserManager()` (`SUPER_ADMIN`, `PRINCIPAL`, `REGISTRAR`).
- `AuthController.RevokeAllSessions` preserves the current session (`SecurityConstants.OwinSessionIdClaim`) only when `keepCurrent` is `true`.
- `AuthController.GetLoginHistory` defaults `pageNumber = 1`, `pageSize = 25`, and scopes visibility via `IsUserManager()`.
- `AuthController` truncates the `User-Agent` header to 256 characters (`null` if whitespace).
- Both controllers catch `AuthFailureException` on auth/user mutations and map `ex.StatusCode` to `ProblemDetailsDto` inside `ApiEnvelope<T>.Fail`.
- `UsersController` requires policy `"RequireUserManager"`, and `UpsertUser` additionally returns HTTP 403 Forbidden if assigning `SecurityConstants.SUPER_ADMIN` when `!_currentUser.IsInRole(SecurityConstants.SUPER_ADMIN)`.
- Client IP resolves from `_currentUser.IpAddress ?? HttpContext.Connection.RemoteIpAddress?.ToString()`; correlation ID resolves from `HttpContext.Items[SecurityConstants.CorrelationIdHeader]` or `HttpContext.TraceIdentifier`.
- `AuthValidators` enforce password length 8..256 on resets/changes/create, OTP length 4..16, and `UpsertUserRequestValidator` restricts `RoleCodes` to non-empty codes in `SecurityConstants.Roles.All`.

## Side Effects
- Delegates authentication, 2FA OTP verification, token refresh, session revocation, password lifecycle, login history, RBAC menu queries, user CRUD/status updates, and role listing to `IAuthService`.
- Resolves `IValidator<T>` instances from `IServiceProvider` and runs `ValidateAndThrowAsync` on auth and user-management mutations.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
