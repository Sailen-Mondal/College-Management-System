# Auth (`CMS.Business/Auth`)

## Overview
Implements authentication, RBAC user/role administration, session management with refresh-token rotation and reuse detection, two-factor OTP challenges, password reset/change flows, and hierarchical menu construction for `CMS.Business`.

## Interface
- `[AuthExceptions.cs:AuthFailureException]`: Sealed exception carrying HTTP `StatusCode`, `Title`, `Message`, and optional `Errors` dictionary for RFC 7807 `ProblemDetails` mapping.
- `[AuthOptions.cs:JwtOptions]`: Options POCO (`SectionName = "Jwt"`) with `NonProdFallbackSigningKey`, `Issuer`, `Audience`, `SigningKey`, `AccessTokenMinutes` (`20`), and `RefreshTokenDays` (`7`).
- `[AuthOptions.cs:AuthPolicyOptions]`: Options POCO (`SectionName = "Auth"`) configuring lockout, refresh grace window, OTP TTL/attempts, password complexity, `ExposeDevOtpPreview`, and `TwoFactorRequiredRoles`.
- `[IAuthService.cs:IAuthService]`: Public contract exposing 18 methods (`LoginAsync`, `VerifyTwoFactorAsync`, `RefreshTokenAsync`, `LogoutAsync`, `ForgotPasswordAsync`, `ResetPasswordAsync`, `ChangePasswordAsync`, `GetMenuForUserAsync`, `ListUserSessionsAsync`, `RevokeSessionAsync`, `RevokeAllSessionsAsync`, `ListLoginHistoryAsync`, `ListUsersAsync`, `GetUserByIdAsync`, `UpsertUserAsync`, `SetUserStatusAsync`, `AdminResetPasswordAsync`, `ListRolesAsync`).
- `[AuthService.cs:AuthService]`: Sealed implementation of `IAuthService` coordinating `IAuthRepository`, `IPasswordHasher`, `IJwtTokenService`, options, optional `IAuditService`, optional `INotificationDispatcher`, and `TimeProvider`.
- `[IJwtTokenService.cs:JwtTokenUserDescriptor]` & `[IJwtTokenService.cs:IssuedAccessToken]`: Access token claim descriptor and issued token record.
- `[IJwtTokenService.cs:IJwtTokenService]` & `[JwtTokenService.cs:JwtTokenService]`: HS256 JWT generation, CSPRNG refresh/opaque token generation, numeric OTP generation, and SHA-256 hex hashing.
- `[IPasswordHasher.cs:HashedPasswordResult]`, `[IPasswordHasher.cs:IPasswordHasher]`, & `[Pbkdf2PasswordHasher.cs:Pbkdf2PasswordHasher]`: PBKDF2-SHA256 (`100,000` iterations, `16`-byte salt, `32`-byte hash) password hashing, fixed-time verification, and policy validation.
- Subdirectories: None.

## Invariants
- `[AuthService.cs:LoginAsync]`: Checks `IsActive` (`403`) before lockout (`423` if `LockoutEndUtc > utcNow`) before password verification (`401` or `423` on failed attempt); triggers 2FA if user has `IsTwoFactorEnabled`, `RequiresTwoFactorByRole`, or any role in `TwoFactorRequiredRoles`.
- `[AuthService.cs:RefreshTokenAsync]`: Accepts only `"Rotated"` or `"GraceWindowAccepted"` statuses; revokes and throws `401` on `"ReuseDetected"`, inactive user, or invalid session.
- `[AuthService.cs:ForgotPasswordAsync]` / `[AuthService.cs:ResetPasswordAsync]` / `[AuthService.cs:ChangePasswordAsync]`: `ForgotPasswordAsync` avoids account enumeration; `ResetPasswordAsync` and `ChangePasswordAsync` enforce `IPasswordHasher.ValidatePasswordPolicy` and password confirmation matching (`ChangePasswordAsync` also disallows reusing current password).
- `[AuthService.cs:RevokeSessionAsync]` / `[AuthService.cs:ListLoginHistoryAsync]`: Non-admin callers can only revoke their own sessions (`UnauthorizedAccessException`) and only view their own login history.
- `[AuthService.cs:UpsertUserAsync]`: New users (`UserId <= 0` or null) require non-whitespace `InitialPassword` validated against password policy; role codes are trimmed, uppercased, and deduplicated; repository `InvalidOperationException` maps to `409` `AuthFailureException`.
- `[JwtTokenService.cs:GenerateAccessToken]`: Requires `SigningKey` of length `>= 32` (`InvalidOperationException`); produces HMAC-SHA256 JWT with `iss`, `aud`, `sub`, `unique_name`, `name`, `email`, `cms_sid`, `jti`, `iat`, `nbf`, `exp`, and optional role/permission/scope claims.
- `[JwtTokenService.cs:GenerateNumericOtp]` & `[JwtTokenService.cs:HashToken]`: OTP digit count must be in `4..10`; `HashToken` rejects null/empty tokens (`ArgumentException`).
- `[Pbkdf2PasswordHasher.cs:VerifyPassword]`: Rejects invalid Base64 or mismatched salt/hash byte lengths and compares digests with `CryptographicOperations.FixedTimeEquals`.

## Side Effects
- Database reads and state mutations via `IAuthRepository` (login outcomes, 2FA challenges, session creation/rotation/revocation, password reset tokens, user CRUD/status updates, menu/role queries).
- Cascading session revocation (`RevokeAllSessionsByUserAsync` or `RevokeSessionAsync`) on user deactivation, admin password reset (when `RevokeExistingSessions == true`), and inactive-user refresh attempts.
- Audit log writes via optional `IAuditService.WriteAsync` across login failures/lockouts/successes, 2FA, token reuse, logout, password changes/resets, session revocations, and user administration.
- Email outbox queueing via optional `INotificationDispatcher.EnqueueAsync` for `"AUTH_2FA_OTP"` and `"AUTH_PASSWORD_RESET_OTP"` when user email is present.
- In-memory cryptographic operations (`RandomNumberGenerator`, `Rfc2898DeriveBytes`, `HMACSHA256`, `SHA256`).

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
