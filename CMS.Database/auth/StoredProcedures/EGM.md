# CMS.Database/auth/StoredProcedures

## Overview
Implements 22 stored procedures in the `auth` schema covering DB readiness health checks, user CRUD and login/password/lockout management, RBAC role/permission/menu lookups, refresh-token session lifecycle with grace-window rotation and reuse revocation, two-factor OTP verification, password reset token consumption, and login history listing.

## Interface
- `[usp_AUTH_HealthCheck.sql:auth.usp_AUTH_HealthCheck]`: Returns `IsHealthy`, `DatabaseName`, `ServerTimeUtc`, and `SqlProductVersion`.
- `[usp_AUTH_LoginHistory_List.sql:auth.usp_AUTH_LoginHistory_List]`: Paginated listing of `auth.LoginHistory` with `TotalCount`.
- `[usp_AUTH_Menu_GetByUser.sql:auth.usp_AUTH_Menu_GetByUser]`: Returns active `auth.MenuItems` authorized for `@UserId`.
- `[usp_AUTH_PasswordReset_Consume.sql:auth.usp_AUTH_PasswordReset_Consume]`: Atomically consumes an active reset OTP, updates password, clears lockout, and revokes active sessions.
- `[usp_AUTH_PasswordReset_Create.sql:auth.usp_AUTH_PasswordReset_Create]`: Invalidates prior unconsumed reset tokens and inserts a new token.
- `[usp_AUTH_Permission_List.sql:auth.usp_AUTH_Permission_List]`: Lists `auth.Permissions` filtered by `@ModuleCode` and `@ActiveOnly`.
- `[usp_AUTH_Role_List.sql:auth.usp_AUTH_Role_List]`: Lists `auth.Roles` with `PermissionCodesCsv`.
- `[usp_AUTH_Session_Create.sql:auth.usp_AUTH_Session_Create]`: Inserts a new session in `auth.UserSessions`.
- `[usp_AUTH_Session_GetById.sql:auth.usp_AUTH_Session_GetById]`: Returns session metadata joined with user and aggregated active `RoleCodesCsv` / `PermissionCodesCsv`.
- `[usp_AUTH_Session_ListByUser.sql:auth.usp_AUTH_Session_ListByUser]`: Lists user sessions with optional active-only filter.
- `[usp_AUTH_Session_Revoke.sql:auth.usp_AUTH_Session_Revoke]`: Revokes a single session (with optional `UserId` ownership check) and returns `RevokedCount`.
- `[usp_AUTH_Session_RevokeAllByUser.sql:auth.usp_AUTH_Session_RevokeAllByUser]`: Revokes all active sessions for `@UserId` excluding optional `@ExcludeSessionId`.
- `[usp_AUTH_Session_Rotate.sql:auth.usp_AUTH_Session_Rotate]`: Atomically rotates refresh tokens with grace window support and reuse-detection revocation.
- `[usp_AUTH_TwoFactor_Create.sql:auth.usp_AUTH_TwoFactor_Create]`: Creates a 2FA OTP challenge in `auth.TwoFactorChallenges`.
- `[usp_AUTH_TwoFactor_Verify.sql:auth.usp_AUTH_TwoFactor_Verify]`: Atomically verifies a 2FA OTP challenge enforcing expiry, single-use, and max attempts.
- `[usp_AUTH_User_ChangePassword.sql:auth.usp_AUTH_User_ChangePassword]`: Updates user password, clears lockout, and optionally revokes other active sessions.
- `[usp_AUTH_User_GetById.sql:auth.usp_AUTH_User_GetById]`: Retrieves user details, `RoleRequiresTwoFactor`, `RoleCodesCsv`, and `PermissionCodesCsv` by `UserId`.
- `[usp_AUTH_User_GetByLogin.sql:auth.usp_AUTH_User_GetByLogin]`: Retrieves TOP 1 user by `Username` or `Email` with roles and permissions.
- `[usp_AUTH_User_List.sql:auth.usp_AUTH_User_List]`: Returns paginated users with `RoleCodesCsv` and `TotalCount`.
- `[usp_AUTH_User_RecordLoginOutcome.sql:auth.usp_AUTH_User_RecordLoginOutcome]`: Updates failed login count/lockout on `auth.Users` and writes `auth.LoginHistory`.
- `[usp_AUTH_User_SetStatus.sql:auth.usp_AUTH_User_SetStatus]`: Updates active/lockout/password-change flags and revokes sessions when deactivated.
- `[usp_AUTH_User_Upsert.sql:auth.usp_AUTH_User_Upsert]`: Creates or updates a user and syncs `auth.UserRoles`.

## Invariants
- All 22 procedures enforce `SET NOCOUNT ON`; all mutating procedures enforce `SET XACT_ABORT ON`.
- `usp_AUTH_PasswordReset_Consume`, `usp_AUTH_Session_Rotate`, and `usp_AUTH_TwoFactor_Verify` wrap state transitions in `BEGIN TRAN / COMMIT TRAN` using `WITH (UPDLOCK, HOLDLOCK)`.
- `usp_AUTH_Session_Rotate` accepts `PreviousRefreshTokenHash` within `PreviousTokenGraceUntilUtc`, and revokes the entire session immediately (`ReuseDetected`) if a stale or unknown token is presented.
- `usp_AUTH_TwoFactor_Verify` defaults `@MaxAttempts` to `5` and enforces single-use and expiry checks.
- `usp_AUTH_User_RecordLoginOutcome` defaults `@MaxFailedAttempts` to `5` and `@LockoutMinutes` to `15`.
- `usp_AUTH_Menu_GetByUser` returns empty if `Users.IsActive <> 1`, grants all active items to active `SUPER_ADMIN`, and otherwise checks active `RolePermissions`.
- `usp_AUTH_User_Upsert` throws `50001` (missing password on create), `50002` (missing/inactive role), `50409` (username/email conflict), or `50003` (missing `UserId` on update).

## Side Effects
- Read-only SELECT: `usp_AUTH_HealthCheck`, `usp_AUTH_LoginHistory_List`, `usp_AUTH_Menu_GetByUser`, `usp_AUTH_Permission_List`, `usp_AUTH_Role_List`, `usp_AUTH_Session_GetById`, `usp_AUTH_Session_ListByUser`, `usp_AUTH_User_GetById`, `usp_AUTH_User_GetByLogin`, `usp_AUTH_User_List`.
- Mutates `auth.Users`, `auth.UserRoles`, `auth.UserSessions`, `auth.PasswordResetTokens`, `auth.TwoFactorChallenges`, and `auth.LoginHistory` in the corresponding write/lifecycle procedures.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
