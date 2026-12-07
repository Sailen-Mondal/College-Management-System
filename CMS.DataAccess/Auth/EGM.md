# CMS.DataAccess/Auth

## Overview
Provides the data-access records, repository contract, and ADO.NET stored-procedure implementation for Module 01 Authentication, Session Management, and RBAC (`auth` schema), covering credential lookup, login outcome tracking, refresh token rotation, dynamic menus, user/role management, password resets, and two-factor OTP challenges.

## Interface
- `[AuthRecords.cs:AuthUserCredentialRecord]` - Credential, lockout, role, permission, and ward-ID projection returned by user login/id lookups.
- `[AuthRecords.cs:LoginOutcomeRecord]` - Login attempt outcome with updated `FailedLoginCount`, `LockoutEndUtc`, and `LoginHistoryId`.
- `[AuthRecords.cs:AuthSessionRecord]` - Persisted refresh-session state including previous token grace window fields.
- `[AuthRecords.cs:SessionRotateResultRecord]` - Refresh token rotation status and updated expiry timestamps.
- `[AuthRecords.cs:TwoFactorVerifyResultRecord]` - 2FA OTP challenge verification status and attempt counter.
- `[AuthRecords.cs:PasswordResetConsumeResultRecord]` - Password reset OTP consumption outcome.
- `[IAuthRepository.cs:IAuthRepository]` - Contract for user credentials, login outcomes, sessions, menus, users, roles, password resets, 2FA challenges, and login history.
- `[SqlAuthRepository.cs:SqlAuthRepository]` - Implementation executing `auth.usp_AUTH_User_GetByLogin`, `auth.usp_AUTH_User_GetById`, `auth.usp_AUTH_User_RecordLoginOutcome`, `auth.usp_AUTH_Session_Create`, `auth.usp_AUTH_Session_GetById`, `auth.usp_AUTH_Session_Rotate`, `auth.usp_AUTH_Session_Revoke`, `auth.usp_AUTH_Session_RevokeAllByUser`, `auth.usp_AUTH_Session_ListByUser`, `auth.usp_AUTH_Menu_GetByUser`, `auth.usp_AUTH_User_List`, `auth.usp_AUTH_User_Upsert`, `auth.usp_AUTH_User_SetStatus`, `auth.usp_AUTH_User_ChangePassword`, `auth.usp_AUTH_Permission_List`, `auth.usp_AUTH_Role_List`, `auth.usp_AUTH_PasswordReset_Create`, `auth.usp_AUTH_PasswordReset_Consume`, `auth.usp_AUTH_TwoFactor_Create`, `auth.usp_AUTH_TwoFactor_Verify`, and `auth.usp_AUTH_LoginHistory_List`.

## Invariants
- `SqlAuthRepository` requires a non-null `ISqlHelper` instance at construction.
- `ListUsersAsync` calls `request.Normalize(200)`; `ListLoginHistoryAsync` clamps `pageNumber >= 1` and `pageSize` between `1` and `200` (default `25`).
- `UpsertUserAsync` treats `UserId <= 0` as `null`, uppercases CSV role codes, and translates SQL errors `50409` -> `InvalidOperationException`, `50003` -> `KeyNotFoundException`, and `50001`/`50002` -> `ArgumentException`.
- `RotateSessionAsync`, `ConsumePasswordResetTokenAsync`, and `VerifyTwoFactorChallengeAsync` return fallback non-null status records (`"NotFound"` or `"InvalidOrExpiredToken"`) when the SP returns no row.
- All `DateTimeOffset` fields are normalized with `DateTimeKind.Utc`.

## Side Effects
- Reads and mutates user accounts, failed-login counters, lockouts, refresh sessions, login history, password reset tokens, and 2FA challenges in the `[auth]` SQL schema.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
