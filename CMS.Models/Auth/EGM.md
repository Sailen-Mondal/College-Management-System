# CMS.Models.Auth

## Overview
Defines authentication, two-factor verification, password lifecycle, RBAC user/role/permission administration, session tracking, login history, refresh token rotation, and dynamic navigation menu DTOs shared between `CMS.Api` and `CMS.Web`.

## Interface
- `[AuthSessionDtos.cs:LoginRequestDto]`: Credential login input (`UsernameOrEmail`, `Password`, optional `OtpCode`, `ChallengeId`, `DeviceInfo`).
- `[AuthSessionDtos.cs:RefreshTokenRequestDto]`: Refresh token rotation input (`SessionId`, `RefreshToken`).
- `[AuthSessionDtos.cs:AuthSessionResponseDto]`: Session token payload (`SessionId`, `AccessToken`, `RefreshToken`, expiry timestamps, `UserId`, `Username`, `FullName`, `RoleCodes`, `RequiresPasswordChange`, `RequiresTwoFactor`, `ChallengeId`, `DevOtpPreview`).
- `[AuthSessionDtos.cs:MenuItemDto]`: Hierarchical navigation menu node (`MenuItemId`, `ParentMenuItemId`, `ModuleCode`, `Title`, `IconSvgKey`, `AreaName`, `ControllerName`, `ActionName`, `RouteUrl`, `DisplayOrder`, `Children`).
- `[AuthManagementDtos.cs:VerifyTwoFactorRequestDto]`, `[AuthManagementDtos.cs:LogoutRequestDto]`, `[AuthManagementDtos.cs:ForgotPasswordRequestDto]`, `[AuthManagementDtos.cs:ForgotPasswordResponseDto]`, `[AuthManagementDtos.cs:ResetPasswordRequestDto]`, `[AuthManagementDtos.cs:ChangePasswordRequestDto]`: 2FA, logout, and self-service password reset/change contracts.
- `[AuthManagementDtos.cs:UserSearchRequestDto]`: Paginated user search filter inheriting `PagedRequest` with `RoleCode` and `IsActive`.
- `[AuthManagementDtos.cs:UserSummaryDto]`, `[AuthManagementDtos.cs:UpsertUserRequestDto]`, `[AuthManagementDtos.cs:SetUserStatusRequestDto]`, `[AuthManagementDtos.cs:AdminResetPasswordRequestDto]`, `[AuthManagementDtos.cs:AdminResetPasswordResponseDto]`: Admin user CRUD, lock/unlock, and password reset contracts.
- `[AuthManagementDtos.cs:RoleSummaryDto]` and `[AuthManagementDtos.cs:PermissionSummaryDto]`: RBAC role and permission metadata contracts.
- `[AuthManagementDtos.cs:UserSessionDto]` and `[AuthManagementDtos.cs:LoginHistoryDto]`: Active session inspection and login audit history DTOs.

## Invariants
- `[AuthManagementDtos.cs:UserSearchRequestDto]` inherits `PagedRequest.Normalize(int maxPageSize = 200)` for pagination bounds clamping.
- All remaining auth DTOs are pure dependency-free POCOs with no runtime validation attributes.

## Side Effects
- None.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
