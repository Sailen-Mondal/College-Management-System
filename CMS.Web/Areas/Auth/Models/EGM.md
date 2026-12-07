# CMS.Web/Areas/Auth/Models

## Overview
ViewModels and BFF session/HTTP helpers for the Auth area (`CMS.Web/Areas/Auth`). Defines DataAnnotation-validated forms for login, 2FA, password workflows, and user/RBAC administration, plus `AuthBffHelper` which bridges `CMS.Api` envelopes and `ProblemDetailsDto` errors to MVC `ModelState`, `InMemoryTokenVault`, and OWIN cookie sign-in.

## Interface
- `AuthBffHelper.cs:ApiCallResult<T>` - `internal sealed class` wrapping `Success`, `StatusCode`, `Data`, `ErrorMessage`, and case-insensitive `FieldErrors`.
- `AuthBffHelper.cs:AuthBffHelper` - `internal static class` exposing `GetAsync<T>`, `PostAsync<T>`, `PatchAsync<T>`, `DeleteAsync<T>`, `SendAsync<T>`, `SignInSession(HttpContextBase, AuthSessionResponseDto)`, `GetCurrentSessionId(ClaimsPrincipal)`, `ApplyErrorsToModelState<T>`, and `TryLoadSidebarMenuAsync()`.
- `AuthViewModels.cs:LoginViewModel` - Login form ViewModel (`UsernameOrEmail`, `Password`, `ReturnUrl`, `InfoMessage`, `ErrorMessage`).
- `AuthViewModels.cs:VerifyOtpViewModel` - 2FA OTP verification ViewModel (`ChallengeId`, `OtpCode`, `Username`, `ReturnUrl`, `DevOtpPreview`, `ErrorMessage`).
- `AuthViewModels.cs:ForgotPasswordViewModel` - Forgot-password request ViewModel (`UsernameOrEmail`, `StatusMessage`, `ErrorMessage`, `DevOtpPreview`, `ExpiresAtUtc`).
- `AuthViewModels.cs:ResetPasswordViewModel` - OTP password reset ViewModel with 8-char minimum and `[Compare("NewPassword")]`.
- `AuthViewModels.cs:ChangePasswordViewModel` - Forced or voluntary password change ViewModel with 8-char minimum and `[Compare("NewPassword")]`.
- `AuthViewModels.cs:UpsertUserFormModel` - Create/edit user form model with `RoleCodes` and optional linkage (`DepartmentId`, `StudentId`, `FacultyId`).
- `AuthViewModels.cs:AuthAdminHubViewModel` - Admin hub ViewModel holding active tab, filters, paged users, roles, sessions, login history, and `UserForm`.

## Invariants
- `AuthBffHelper.SignInSession` throws `ArgumentNullException` for null inputs and `InvalidOperationException` if `SessionId` or `AccessToken` is blank; it stores tokens in `InMemoryTokenVault.Shared` and writes only `cms_sid` (`SecurityConstants.OwinSessionIdClaim`), identity claims, and non-empty `Role` claims into the non-persistent OWIN cookie.
- `AuthBffHelper.SendAsync` returns `Success == true` only when HTTP status is 2xx and `ApiEnvelope<T>.Success` is `true`, converting transport/timeout exceptions into 503/504 `ApiCallResult<T>` values without throwing.
- `ApplyErrorsToModelState` prefers field-level errors and falls back to top-level `ErrorMessage` only when no field errors exist.

## Side Effects
- Sends HTTP requests via `CmsApiClientFactory.Instance`.
- `SignInSession` mutates `InMemoryTokenVault.Shared` and signs out/in via `HttpContextBase.GetOwinContext().Authentication`.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
