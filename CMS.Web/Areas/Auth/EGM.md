# CMS.Web/Areas/Auth

## Overview
ASP.NET MVC 5 Area package for Module 01 (Auth, RBAC, and Session Management). Registers the `Auth` route namespace (`Auth/{controller}/{action}/{id}`) and groups credential/2FA flows, the admin user/session hub, OWIN + `InMemoryTokenVault` sign-in helpers, and validated ViewModels.

## Interface
- `AuthAreaRegistration.cs:AuthAreaRegistration` - `AreaRegistration` subclass with `AreaName => "Auth"`, mapping `"Auth_default"` to `CMS.Web.Areas.Auth.Controllers` (`Home/Index` default).
- `./Controllers/EGM.md` - `AccountController` (login, 2FA OTP, password recovery/change, logout) and role-restricted `HomeController` (users, roles, sessions, login history).
- `./Models/EGM.md` - `AuthBffHelper`, `ApiCallResult<T>`, and validated ViewModels (`LoginViewModel`, `VerifyOtpViewModel`, `ForgotPasswordViewModel`, `ResetPasswordViewModel`, `ChangePasswordViewModel`, `UpsertUserFormModel`, `AuthAdminHubViewModel`).

## Invariants
- Route `"Auth_default"` restricts controller resolution strictly to `CMS.Web.Areas.Auth.Controllers`.
- OWIN cookies store only the `cms_sid` session ID, identity claims, and roles; JWT access and refresh tokens remain server-side in `InMemoryTokenVault.Shared`.

## Side Effects
- `AuthAreaRegistration.RegisterArea` registers `"Auth_default"` in `AreaRegistrationContext`.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
