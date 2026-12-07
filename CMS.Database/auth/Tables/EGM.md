# CMS.Database/auth/Tables

## Overview
Defines the 10 core tables for authentication, RBAC authorization, hierarchical navigation menus, refresh-token sessions, two-factor and password-reset OTP challenges, and login history auditing under the `auth` schema.

## Interface
- `[Users.sql:auth.Users]`: User accounts table (`UserId` PK, `Username` UQ, `Email` UQ, `FullName`, `PasswordHash`, `PasswordSalt`, `DepartmentId`, `StudentId`, `FacultyId`, `IsActive`, `MustChangePassword`, `IsTwoFactorEnabled`, `FailedLoginCount`, `LockoutEndUtc`, `LastLoginAtUtc`, `PasswordUpdatedAtUtc`, `CreatedAtUtc`, `UpdatedAtUtc`).
- `[Roles.sql:auth.Roles]`: RBAC roles and per-role 2FA requirement flags (`RoleId` PK, `RoleCode` UQ, `RoleName`, `Description`, `RequiresTwoFactor`, `IsSystemRole`, `IsActive`, `CreatedAtUtc`).
- `[Permissions.sql:auth.Permissions]`: Fine-grained permissions (`PermissionId` PK, `PermissionCode` UQ, `ModuleCode`, `Description`, `IsActive`).
- `[UserRoles.sql:auth.UserRoles]`: User-to-role join table with composite PK `(UserId, RoleId)`.
- `[RolePermissions.sql:auth.RolePermissions]`: Role-to-permission join table with composite PK `(RoleId, PermissionId)`.
- `[MenuItems.sql:auth.MenuItems]`: Self-referencing hierarchical navigation menus (`MenuItemId` PK, `ParentMenuItemId`, `ModuleCode`, `Title`, `IconSvgKey`, `AreaName`, `ControllerName`, `ActionName`, `RouteUrl`, `RequiredPermissionCode`, `DisplayOrder`, `IsActive`).
- `[UserSessions.sql:auth.UserSessions]`: Refresh-token sessions supporting rotation grace windows and revocation (`SessionId` PK, `UserId`, `RefreshTokenHash`, `PreviousRefreshTokenHash`, `PreviousTokenGraceUntilUtc`, `AccessTokenExpiresAtUtc`, `RefreshTokenExpiresAtUtc`, `DeviceInfo`, `IpAddress`, `IsRevoked`, `RevokedAtUtc`, `CreatedAtUtc`, `LastActivityAtUtc`).
- `[TwoFactorChallenges.sql:auth.TwoFactorChallenges]`: Hashed 2FA OTP challenges (`ChallengeId` PK, `UserId`, `OtpHash`, `Purpose`, `ExpiresAtUtc`, `VerifiedAtUtc`, `AttemptCount`, `CreatedAtUtc`).
- `[PasswordResetTokens.sql:auth.PasswordResetTokens]`: Single-use hashed password reset tokens (`TokenId` PK, `UserId`, `OtpHash`, `ExpiresAtUtc`, `ConsumedAtUtc`, `CreatedAtUtc`).
- `[LoginHistory.sql:auth.LoginHistory]`: Audit log of successful and failed login attempts (`LoginHistoryId` PK, `UserId`, `UsernameAttempted`, `IsSuccess`, `FailureReason`, `IpAddress`, `UserAgent`, `OccurredAtUtc`).

## Invariants
- Enforces primary keys on all 10 tables and unique constraints on `auth.Users(Username)`, `auth.Users(Email)`, `auth.Roles(RoleCode)`, and `auth.Permissions(PermissionCode)`.
- Enforces foreign keys on `UserRoles`, `RolePermissions`, `MenuItems` (self-FK), `UserSessions`, `TwoFactorChallenges`, `PasswordResetTokens`, and `LoginHistory` (nullable `UserId`).
- Domain links `DepartmentId`, `StudentId`, and `FacultyId` on `auth.Users` are nullable `BIGINT` values without cross-schema FKs.
- Filtered indexes `IX_auth_PasswordResetTokens_UserActive` (`ConsumedAtUtc IS NULL`) and `IX_auth_LoginHistory_User` (`UserId IS NOT NULL`) optimize active lookups.

## Side Effects
- Static DDL definitions creating 10 `[auth]` schema tables, primary/unique/foreign-key/default constraints, and nonclustered indexes; no runtime data mutations.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
