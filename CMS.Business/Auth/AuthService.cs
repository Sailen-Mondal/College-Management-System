// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: Implements authentication, lockout, 2FA OTP, refresh rotation grace, menu tree, and user/role admin.

using System.Globalization;
using System.Text.Json;
using CMS.Business.Common;
using CMS.DataAccess.Auth;
using CMS.Models.Auth;
using CMS.Models.Common;
using Microsoft.Extensions.Options;

namespace CMS.Business.Auth
{
    public sealed class AuthService : IAuthService
    {
        private readonly IAuthRepository _authRepository;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IJwtTokenService _jwtTokenService;
        private readonly JwtOptions _jwtOptions;
        private readonly AuthPolicyOptions _policy;
        private readonly IAuditService? _auditService;
        private readonly INotificationDispatcher? _notificationDispatcher;
        private readonly TimeProvider _timeProvider;

        public AuthService(
            IAuthRepository authRepository,
            IPasswordHasher passwordHasher,
            IJwtTokenService jwtTokenService,
            IOptions<JwtOptions>? jwtOptions = null,
            IOptions<AuthPolicyOptions>? policyOptions = null,
            IAuditService? auditService = null,
            INotificationDispatcher? notificationDispatcher = null,
            TimeProvider? timeProvider = null)
        {
            ArgumentNullException.ThrowIfNull(authRepository);
            ArgumentNullException.ThrowIfNull(passwordHasher);
            ArgumentNullException.ThrowIfNull(jwtTokenService);

            _authRepository = authRepository;
            _passwordHasher = passwordHasher;
            _jwtTokenService = jwtTokenService;
            _jwtOptions = jwtOptions?.Value ?? new JwtOptions();
            _policy = policyOptions?.Value ?? new AuthPolicyOptions();
            _auditService = auditService;
            _notificationDispatcher = notificationDispatcher;
            _timeProvider = timeProvider ?? TimeProvider.System;
        }

        public async Task<AuthSessionResponseDto> LoginAsync(
            LoginRequestDto request,
            string? ipAddress,
            string? userAgent,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var usernameOrEmail = request.UsernameOrEmail?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(usernameOrEmail) || string.IsNullOrEmpty(request.Password))
            {
                throw new AuthFailureException(400, "Invalid Request", "Username/email and password are required.");
            }

            var utcNow = _timeProvider.GetUtcNow();
            var maxAttempts = _policy.MaxFailedAttempts > 0 ? _policy.MaxFailedAttempts : 5;
            var lockoutMinutes = _policy.LockoutMinutes > 0 ? _policy.LockoutMinutes : 15;

            var user = await _authRepository
                .GetUserByLoginAsync(usernameOrEmail, cancellationToken)
                .ConfigureAwait(false);

            if (user is null)
            {
                await _authRepository.RecordLoginOutcomeAsync(
                    null, usernameOrEmail, false, "USER_NOT_FOUND", maxAttempts, lockoutMinutes, ipAddress, userAgent, false, cancellationToken)
                    .ConfigureAwait(false);

                throw new AuthFailureException(401, "Invalid Credentials", "Invalid username/email or password.");
            }

            if (!user.IsActive)
            {
                await _authRepository.RecordLoginOutcomeAsync(
                    user.UserId, usernameOrEmail, false, "ACCOUNT_INACTIVE", maxAttempts, lockoutMinutes, ipAddress, userAgent, false, cancellationToken)
                    .ConfigureAwait(false);

                await TryAuditAsync(user.UserId, "LOGIN_BLOCKED", "auth.Users", user.UserId, new { Reason = "ACCOUNT_INACTIVE" }, ipAddress, cancellationToken)
                    .ConfigureAwait(false);

                throw new AuthFailureException(403, "Account Disabled", "Your account is currently deactivated. Contact an administrator.");
            }

            if (user.LockoutEndUtc.HasValue && user.LockoutEndUtc.Value > utcNow)
            {
                await _authRepository.RecordLoginOutcomeAsync(
                    user.UserId, usernameOrEmail, false, "ACCOUNT_LOCKED", maxAttempts, lockoutMinutes, ipAddress, userAgent, false, cancellationToken)
                    .ConfigureAwait(false);

                throw new AuthFailureException(
                    423,
                    "Account Locked",
                    $"Account is locked until {user.LockoutEndUtc.Value:dd-MMM-yyyy HH:mm} UTC due to repeated failed logins.");
            }

            if (!_passwordHasher.VerifyPassword(request.Password, user.PasswordHash, user.PasswordSalt))
            {
                var outcome = await _authRepository.RecordLoginOutcomeAsync(
                    user.UserId, usernameOrEmail, false, "INVALID_PASSWORD", maxAttempts, lockoutMinutes, ipAddress, userAgent, true, cancellationToken)
                    .ConfigureAwait(false);

                await TryAuditAsync(user.UserId, "LOGIN_FAILED", "auth.Users", user.UserId, new { outcome.FailedLoginCount }, ipAddress, cancellationToken)
                    .ConfigureAwait(false);

                if (outcome.LockoutEndUtc.HasValue && outcome.LockoutEndUtc.Value > utcNow)
                {
                    await TryAuditAsync(user.UserId, "ACCOUNT_LOCKED", "auth.Users", user.UserId, new { outcome.LockoutEndUtc }, ipAddress, cancellationToken)
                        .ConfigureAwait(false);

                    throw new AuthFailureException(
                        423,
                        "Account Locked",
                        $"Account locked after {maxAttempts} failed login attempts. Try again after {outcome.LockoutEndUtc.Value:dd-MMM-yyyy HH:mm} UTC.");
                }

                throw new AuthFailureException(401, "Invalid Credentials", "Invalid username/email or password.");
            }

            if (RequiresTwoFactor(user))
            {
                if (!string.IsNullOrWhiteSpace(request.ChallengeId) && !string.IsNullOrWhiteSpace(request.OtpCode))
                {
                    return await VerifyTwoFactorInternalAsync(
                        request.ChallengeId.Trim(),
                        request.OtpCode.Trim(),
                        request.DeviceInfo,
                        ipAddress,
                        userAgent,
                        utcNow,
                        cancellationToken).ConfigureAwait(false);
                }

                var otpMinutes = _policy.TwoFactorOtpMinutes > 0 ? _policy.TwoFactorOtpMinutes : 5;
                var challengeId = _jwtTokenService.GenerateOpaqueIdentifier();
                var otp = _jwtTokenService.GenerateNumericOtp(6);
                var otpHash = _jwtTokenService.HashToken(otp);

                await _authRepository.CreateTwoFactorChallengeAsync(
                    challengeId,
                    user.UserId,
                    otpHash,
                    "LOGIN_2FA",
                    utcNow.AddMinutes(otpMinutes).UtcDateTime,
                    cancellationToken).ConfigureAwait(false);

                await TryEnqueueOtpNotificationAsync(
                    "AUTH_2FA_OTP",
                    user.Email,
                    "CMS Two-Factor Verification Code",
                    new { user.Username, Otp = otp, ExpiresInMinutes = otpMinutes },
                    cancellationToken).ConfigureAwait(false);

                await TryAuditAsync(user.UserId, "TWO_FACTOR_CHALLENGED", "auth.TwoFactorChallenges", challengeId, new { user.Username }, ipAddress, cancellationToken)
                    .ConfigureAwait(false);

                return new AuthSessionResponseDto
                {
                    SessionId = string.Empty,
                    AccessToken = string.Empty,
                    RefreshToken = string.Empty,
                    UserId = user.UserId,
                    Username = user.Username,
                    FullName = user.FullName,
                    RoleCodes = user.RoleCodes.ToList(),
                    RequiresPasswordChange = user.MustChangePassword,
                    RequiresTwoFactor = true,
                    ChallengeId = challengeId,
                    DevOtpPreview = _policy.ExposeDevOtpPreview ? otp : null
                };
            }

            return await IssueSessionAsync(user, request.DeviceInfo, ipAddress, userAgent, utcNow, cancellationToken)
                .ConfigureAwait(false);
        }

        public Task<AuthSessionResponseDto> VerifyTwoFactorAsync(
            VerifyTwoFactorRequestDto request,
            string? ipAddress,
            string? userAgent,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (string.IsNullOrWhiteSpace(request.ChallengeId) || string.IsNullOrWhiteSpace(request.OtpCode))
            {
                throw new AuthFailureException(400, "Invalid Request", "ChallengeId and OtpCode are required.");
            }

            return VerifyTwoFactorInternalAsync(
                request.ChallengeId.Trim(),
                request.OtpCode.Trim(),
                request.DeviceInfo,
                ipAddress,
                userAgent,
                _timeProvider.GetUtcNow(),
                cancellationToken);
        }

        public async Task<AuthSessionResponseDto> RefreshTokenAsync(
            RefreshTokenRequestDto request,
            string? ipAddress,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (string.IsNullOrWhiteSpace(request.SessionId) || string.IsNullOrWhiteSpace(request.RefreshToken))
            {
                throw new AuthFailureException(400, "Invalid Request", "SessionId and RefreshToken are required.");
            }

            var utcNow = _timeProvider.GetUtcNow();
            var presentedRefreshToken = request.RefreshToken.Trim();
            var presentedHash = _jwtTokenService.HashToken(presentedRefreshToken);
            var newRefreshToken = _jwtTokenService.GenerateRefreshToken();
            var newRefreshHash = _jwtTokenService.HashToken(newRefreshToken);
            var accessMinutes = _jwtOptions.AccessTokenMinutes > 0 ? _jwtOptions.AccessTokenMinutes : 20;
            var refreshDays = _jwtOptions.RefreshTokenDays > 0 ? _jwtOptions.RefreshTokenDays : 7;
            var graceSeconds = _policy.RefreshGraceSeconds > 0 ? _policy.RefreshGraceSeconds : 15;
            var newAccessExpiry = utcNow.AddMinutes(accessMinutes);
            var newRefreshExpiry = utcNow.AddDays(refreshDays);

            var rotateResult = await _authRepository.RotateSessionAsync(
                request.SessionId.Trim(),
                presentedHash,
                newRefreshHash,
                newAccessExpiry.UtcDateTime,
                newRefreshExpiry.UtcDateTime,
                graceSeconds,
                cancellationToken).ConfigureAwait(false);

            if (string.Equals(rotateResult.RotationStatus, "ReuseDetected", StringComparison.OrdinalIgnoreCase))
            {
                await TryAuditAsync(
                    rotateResult.UserId > 0 ? rotateResult.UserId : null,
                    "REFRESH_TOKEN_REUSE",
                    "auth.UserSessions",
                    request.SessionId.Trim(),
                    new { Reason = "Token reuse outside grace window" },
                    ipAddress,
                    cancellationToken).ConfigureAwait(false);

                throw new AuthFailureException(401, "Session Revoked", "Refresh token reuse detected. Please log in again.");
            }

            var isRotated = string.Equals(rotateResult.RotationStatus, "Rotated", StringComparison.OrdinalIgnoreCase);
            var isGraceHit = string.Equals(rotateResult.RotationStatus, "GraceWindowAccepted", StringComparison.OrdinalIgnoreCase);
            if (!isRotated && !isGraceHit)
            {
                throw new AuthFailureException(401, "Invalid Session", "Refresh session is invalid, expired, or revoked.");
            }

            var user = await _authRepository
                .GetUserCredentialByIdAsync(rotateResult.UserId, cancellationToken)
                .ConfigureAwait(false);

            if (user is null || !user.IsActive)
            {
                await _authRepository.RevokeSessionAsync(rotateResult.SessionId, null, cancellationToken).ConfigureAwait(false);
                throw new AuthFailureException(401, "Account Disabled", "User account is inactive or unavailable.");
            }

            var accessToken = _jwtTokenService.GenerateAccessToken(BuildJwtDescriptor(user, rotateResult.SessionId), utcNow);

            return new AuthSessionResponseDto
            {
                SessionId = rotateResult.SessionId,
                AccessToken = accessToken.Token,
                RefreshToken = isRotated ? newRefreshToken : presentedRefreshToken,
                AccessTokenExpiresAtUtc = accessToken.ExpiresAtUtc,
                RefreshTokenExpiresAtUtc = rotateResult.RefreshTokenExpiresAtUtc ?? newRefreshExpiry,
                UserId = user.UserId,
                Username = user.Username,
                FullName = user.FullName,
                RoleCodes = user.RoleCodes.ToList(),
                RequiresPasswordChange = user.MustChangePassword,
                RequiresTwoFactor = false
            };
        }

        public async Task LogoutAsync(
            string? sessionId,
            long? actorUserId,
            string? ipAddress,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                return;
            }

            var trimmed = sessionId.Trim();
            await _authRepository.RevokeSessionAsync(trimmed, null, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync(actorUserId, "LOGOUT", "auth.UserSessions", trimmed, new { SessionId = trimmed }, ipAddress, cancellationToken)
                .ConfigureAwait(false);
        }

        public async Task<ForgotPasswordResponseDto> ForgotPasswordAsync(
            ForgotPasswordRequestDto request,
            string? ipAddress,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var identifier = request.UsernameOrEmail?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(identifier))
            {
                throw new AuthFailureException(400, "Invalid Request", "Username or email is required.");
            }

            const string genericMessage = "If a matching active account exists, a password reset OTP has been dispatched.";
            var user = await _authRepository.GetUserByLoginAsync(identifier, cancellationToken).ConfigureAwait(false);
            if (user is null || !user.IsActive)
            {
                return new ForgotPasswordResponseDto { Message = genericMessage };
            }

            var utcNow = _timeProvider.GetUtcNow();
            var resetMinutes = _policy.PasswordResetOtpMinutes > 0 ? _policy.PasswordResetOtpMinutes : 15;
            var expiresAtUtc = utcNow.AddMinutes(resetMinutes);
            var otp = _jwtTokenService.GenerateNumericOtp(6);
            var otpHash = _jwtTokenService.HashToken(otp);

            await _authRepository.CreatePasswordResetTokenAsync(
                user.UserId,
                otpHash,
                expiresAtUtc.UtcDateTime,
                cancellationToken).ConfigureAwait(false);

            await TryEnqueueOtpNotificationAsync(
                "AUTH_PASSWORD_RESET_OTP",
                user.Email,
                "CMS Password Reset OTP",
                new { user.Username, Otp = otp, ExpiresInMinutes = resetMinutes },
                cancellationToken).ConfigureAwait(false);

            await TryAuditAsync(user.UserId, "PASSWORD_RESET_REQUEST", "auth.PasswordResetTokens", user.UserId, new { user.Username }, ipAddress, cancellationToken)
                .ConfigureAwait(false);

            return new ForgotPasswordResponseDto
            {
                Message = genericMessage,
                ExpiresAtUtc = expiresAtUtc,
                DevOtpPreview = _policy.ExposeDevOtpPreview ? otp : null
            };
        }

        public async Task ResetPasswordAsync(
            ResetPasswordRequestDto request,
            string? ipAddress,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (string.IsNullOrWhiteSpace(request.UsernameOrEmail) || string.IsNullOrWhiteSpace(request.OtpCode))
            {
                throw new AuthFailureException(400, "Invalid Request", "Username/email and OTP code are required.");
            }

            if (!string.IsNullOrEmpty(request.ConfirmPassword)
                && !string.Equals(request.NewPassword, request.ConfirmPassword, StringComparison.Ordinal))
            {
                throw new AuthFailureException(
                    400,
                    "Validation Failed",
                    "NewPassword and ConfirmPassword do not match.",
                    new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["confirmPassword"] = new[] { "Confirm password must match the new password." }
                    });
            }

            ValidatePasswordStrengthOrThrow(request.NewPassword, "newPassword");

            var user = await _authRepository
                .GetUserByLoginAsync(request.UsernameOrEmail.Trim(), cancellationToken)
                .ConfigureAwait(false);

            if (user is null || !user.IsActive)
            {
                throw new AuthFailureException(400, "Invalid or Expired OTP", "The password reset OTP is invalid or has expired.");
            }

            var hashed = _passwordHasher.HashPassword(request.NewPassword);
            var otpHash = _jwtTokenService.HashToken(request.OtpCode.Trim());

            var result = await _authRepository.ConsumePasswordResetTokenAsync(
                user.UserId,
                otpHash,
                hashed.Hash,
                hashed.Salt,
                cancellationToken).ConfigureAwait(false);

            if (!result.IsConsumed)
            {
                throw new AuthFailureException(400, "Invalid or Expired OTP", "The password reset OTP is invalid or has expired.");
            }

            await TryAuditAsync(user.UserId, "PASSWORD_RESET", "auth.Users", user.UserId, new { SessionsRevoked = true }, ipAddress, cancellationToken)
                .ConfigureAwait(false);
        }

        public async Task ChangePasswordAsync(
            long userId,
            ChangePasswordRequestDto request,
            string? ipAddress,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (!string.IsNullOrEmpty(request.ConfirmPassword)
                && !string.Equals(request.NewPassword, request.ConfirmPassword, StringComparison.Ordinal))
            {
                throw new AuthFailureException(
                    400,
                    "Validation Failed",
                    "NewPassword and ConfirmPassword do not match.",
                    new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["confirmPassword"] = new[] { "Confirm password must match the new password." }
                    });
            }

            var user = await _authRepository.GetUserCredentialByIdAsync(userId, cancellationToken).ConfigureAwait(false);
            if (user is null)
            {
                throw new KeyNotFoundException($"User {userId} was not found.");
            }

            if (!_passwordHasher.VerifyPassword(request.CurrentPassword, user.PasswordHash, user.PasswordSalt))
            {
                throw new AuthFailureException(400, "Invalid Current Password", "Current password is incorrect.");
            }

            if (string.Equals(request.CurrentPassword, request.NewPassword, StringComparison.Ordinal))
            {
                throw new AuthFailureException(400, "Password Policy Violation", "New password must be different from current password.");
            }

            ValidatePasswordStrengthOrThrow(request.NewPassword, "newPassword");

            var hashed = _passwordHasher.HashPassword(request.NewPassword);
            await _authRepository.ChangePasswordAsync(userId, hashed.Hash, hashed.Salt, false, false, null, cancellationToken)
                .ConfigureAwait(false);

            await TryAuditAsync(userId, "PASSWORD_CHANGE", "auth.Users", userId, new { MustChangePassword = false }, ipAddress, cancellationToken)
                .ConfigureAwait(false);
        }

        public async Task<IReadOnlyList<MenuItemDto>> GetMenuForUserAsync(
            long userId,
            CancellationToken cancellationToken = default)
        {
            if (userId <= 0)
            {
                throw new ArgumentException("Valid UserId is required.", nameof(userId));
            }

            var flatItems = await _authRepository.GetMenuByUserAsync(userId, cancellationToken).ConfigureAwait(false);
            return BuildMenuTree(flatItems);
        }

        public async Task<IReadOnlyList<UserSessionDto>> ListUserSessionsAsync(
            long userId,
            string? currentSessionId,
            CancellationToken cancellationToken = default)
        {
            var sessions = await _authRepository.ListSessionsByUserAsync(userId, true, cancellationToken).ConfigureAwait(false);
            foreach (var session in sessions)
            {
                session.IsCurrentSession = !string.IsNullOrWhiteSpace(currentSessionId)
                    && string.Equals(session.SessionId, currentSessionId, StringComparison.Ordinal);
            }

            return sessions;
        }

        public async Task RevokeSessionAsync(
            long actorUserId,
            bool isAdmin,
            string sessionId,
            string? ipAddress,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                throw new ArgumentException("SessionId is required.", nameof(sessionId));
            }

            var trimmed = sessionId.Trim();
            var session = await _authRepository.GetSessionByIdAsync(trimmed, cancellationToken).ConfigureAwait(false);
            if (session is null)
            {
                throw new KeyNotFoundException($"Session '{trimmed}' was not found.");
            }

            if (!isAdmin && session.UserId != actorUserId)
            {
                throw new UnauthorizedAccessException("Cannot revoke another user's session.");
            }

            await _authRepository.RevokeSessionAsync(trimmed, isAdmin ? null : actorUserId, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync(actorUserId, "SESSION_REVOKE", "auth.UserSessions", trimmed, new { session.UserId }, ipAddress, cancellationToken)
                .ConfigureAwait(false);
        }

        public async Task<int> RevokeAllSessionsAsync(
            long userId,
            string? exceptSessionId,
            string? ipAddress,
            CancellationToken cancellationToken = default)
        {
            var revokedCount = await _authRepository
                .RevokeAllSessionsByUserAsync(userId, exceptSessionId, cancellationToken)
                .ConfigureAwait(false);

            await TryAuditAsync(
                userId,
                "SESSION_REVOKE_ALL",
                "auth.UserSessions",
                userId,
                new { RevokedCount = revokedCount, KeptCurrentSession = !string.IsNullOrWhiteSpace(exceptSessionId) },
                ipAddress,
                cancellationToken).ConfigureAwait(false);

            return revokedCount;
        }

        public Task<PagedResult<LoginHistoryDto>> ListLoginHistoryAsync(
            long? targetUserId,
            long actorUserId,
            bool isAdmin,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            var scopedUserId = isAdmin ? targetUserId : actorUserId;
            var safePage = pageNumber < 1 ? 1 : pageNumber;
            var safeSize = pageSize < 1 ? 25 : Math.Min(pageSize, 200);

            return _authRepository.ListLoginHistoryAsync(scopedUserId, safePage, safeSize, cancellationToken);
        }

        public Task<PagedResult<UserSummaryDto>> ListUsersAsync(
            UserSearchRequestDto request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            request.Normalize(200);
            return _authRepository.ListUsersAsync(request, cancellationToken);
        }

        public async Task<UserSummaryDto> GetUserByIdAsync(long userId, CancellationToken cancellationToken = default)
        {
            var record = await _authRepository.GetUserCredentialByIdAsync(userId, cancellationToken).ConfigureAwait(false);
            if (record is null)
            {
                throw new KeyNotFoundException($"User {userId} was not found.");
            }

            return new UserSummaryDto
            {
                UserId = record.UserId,
                Username = record.Username,
                Email = record.Email,
                FullName = record.FullName,
                DepartmentId = record.DepartmentId,
                StudentId = record.StudentId,
                FacultyId = record.FacultyId,
                IsActive = record.IsActive,
                MustChangePassword = record.MustChangePassword,
                IsTwoFactorEnabled = record.IsTwoFactorEnabled,
                FailedLoginCount = record.FailedLoginCount,
                LockoutEndUtc = record.LockoutEndUtc,
                LastLoginAtUtc = record.LastLoginAtUtc,
                PasswordUpdatedAtUtc = record.PasswordUpdatedAtUtc,
                CreatedAtUtc = record.CreatedAtUtc,
                UpdatedAtUtc = record.UpdatedAtUtc,
                RoleCodes = record.RoleCodes.ToList(),
                PermissionCodes = record.PermissionCodes.ToList()
            };
        }

        public async Task<long> UpsertUserAsync(
            UpsertUserRequestDto request,
            long actorUserId,
            string? ipAddress,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var isCreate = !request.UserId.HasValue || request.UserId.Value <= 0;
            string? passwordHash = null;
            string? passwordSalt = null;

            if (isCreate && string.IsNullOrWhiteSpace(request.InitialPassword))
            {
                throw new AuthFailureException(
                    400,
                    "Validation Failed",
                    "InitialPassword is required when creating a user.",
                    new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["initialPassword"] = new[] { "Initial password is required for new users." }
                    });
            }

            if (!string.IsNullOrWhiteSpace(request.InitialPassword))
            {
                ValidatePasswordStrengthOrThrow(request.InitialPassword, "initialPassword");
                var hashed = _passwordHasher.HashPassword(request.InitialPassword);
                passwordHash = hashed.Hash;
                passwordSalt = hashed.Salt;
            }

            request.Username = request.Username.Trim();
            request.Email = request.Email.Trim();
            request.FullName = request.FullName.Trim();
            request.RoleCodes = request.RoleCodes
                .Where(r => !string.IsNullOrWhiteSpace(r))
                .Select(r => r.Trim().ToUpperInvariant())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            long savedUserId;
            try
            {
                savedUserId = await _authRepository
                    .UpsertUserAsync(request, passwordHash, passwordSalt, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (InvalidOperationException ex)
            {
                throw new AuthFailureException(409, "User Conflict", ex.Message);
            }

            await TryAuditAsync(
                actorUserId,
                isCreate ? "CREATE" : "UPDATE",
                "auth.Users",
                savedUserId,
                new
                {
                    request.Username,
                    request.Email,
                    request.FullName,
                    request.IsActive,
                    request.IsTwoFactorEnabled,
                    request.MustChangePassword,
                    request.RoleCodes
                },
                ipAddress,
                cancellationToken).ConfigureAwait(false);

            return savedUserId;
        }

        public async Task SetUserStatusAsync(
            long userId,
            SetUserStatusRequestDto request,
            long actorUserId,
            string? ipAddress,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (userId <= 0)
            {
                throw new ArgumentException("Valid UserId is required.", nameof(userId));
            }

            var updated = await _authRepository
                .SetUserStatusAsync(userId, request.IsActive, request.UnlockAccount, null, cancellationToken)
                .ConfigureAwait(false);

            if (updated == 0)
            {
                throw new KeyNotFoundException($"User {userId} was not found.");
            }

            if (!request.IsActive)
            {
                await _authRepository.RevokeAllSessionsByUserAsync(userId, null, cancellationToken).ConfigureAwait(false);
            }

            await TryAuditAsync(
                actorUserId,
                "STATUS_CHANGE",
                "auth.Users",
                userId,
                new { request.IsActive, request.UnlockAccount, request.Reason },
                ipAddress,
                cancellationToken).ConfigureAwait(false);
        }

        public async Task<AdminResetPasswordResponseDto> AdminResetPasswordAsync(
            long userId,
            AdminResetPasswordRequestDto request,
            long actorUserId,
            string? ipAddress,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (userId <= 0)
            {
                throw new ArgumentException("Valid UserId is required.", nameof(userId));
            }

            ValidatePasswordStrengthOrThrow(request.NewPassword, "newPassword");
            var hashed = _passwordHasher.HashPassword(request.NewPassword);

            var updated = await _authRepository
                .ChangePasswordAsync(userId, hashed.Hash, hashed.Salt, request.MustChangePassword, false, null, cancellationToken)
                .ConfigureAwait(false);

            if (updated == 0)
            {
                throw new KeyNotFoundException($"User {userId} was not found.");
            }

            var revokedCount = 0;
            if (request.RevokeExistingSessions)
            {
                revokedCount = await _authRepository
                    .RevokeAllSessionsByUserAsync(userId, null, cancellationToken)
                    .ConfigureAwait(false);
            }

            await TryAuditAsync(
                actorUserId,
                "ADMIN_PASSWORD_RESET",
                "auth.Users",
                userId,
                new { request.MustChangePassword, RevokedSessions = revokedCount },
                ipAddress,
                cancellationToken).ConfigureAwait(false);

            return new AdminResetPasswordResponseDto
            {
                UserId = userId,
                MustChangePassword = request.MustChangePassword,
                RevokedSessionCount = revokedCount
            };
        }

        public Task<IReadOnlyList<RoleSummaryDto>> ListRolesAsync(CancellationToken cancellationToken = default)
        {
            return _authRepository.ListRolesAsync(true, cancellationToken);
        }

        private async Task<AuthSessionResponseDto> VerifyTwoFactorInternalAsync(
            string challengeId,
            string otpCode,
            string? deviceInfo,
            string? ipAddress,
            string? userAgent,
            DateTimeOffset utcNow,
            CancellationToken cancellationToken)
        {
            var otpHash = _jwtTokenService.HashToken(otpCode);
            var maxAttempts = _policy.TwoFactorMaxAttempts > 0 ? _policy.TwoFactorMaxAttempts : 5;

            var verifyResult = await _authRepository
                .VerifyTwoFactorChallengeAsync(challengeId, otpHash, maxAttempts, cancellationToken)
                .ConfigureAwait(false);

            if (string.Equals(verifyResult.VerificationStatus, "Expired", StringComparison.OrdinalIgnoreCase))
            {
                throw new AuthFailureException(401, "OTP Expired", "Two-factor verification code has expired. Please log in again.");
            }

            if (string.Equals(verifyResult.VerificationStatus, "MaxAttemptsExceeded", StringComparison.OrdinalIgnoreCase))
            {
                throw new AuthFailureException(423, "Challenge Locked", "Maximum OTP attempts exceeded. Please log in again.");
            }

            if (string.Equals(verifyResult.VerificationStatus, "InvalidCode", StringComparison.OrdinalIgnoreCase))
            {
                await TryAuditAsync(
                    verifyResult.UserId > 0 ? verifyResult.UserId : null,
                    "TWO_FACTOR_FAILED",
                    "auth.TwoFactorChallenges",
                    challengeId,
                    new { verifyResult.AttemptCount },
                    ipAddress,
                    cancellationToken).ConfigureAwait(false);

                throw new AuthFailureException(401, "Invalid OTP", "The two-factor verification code is incorrect.");
            }

            if (!verifyResult.IsVerified
                || !string.Equals(verifyResult.VerificationStatus, "Verified", StringComparison.OrdinalIgnoreCase)
                || verifyResult.UserId <= 0)
            {
                throw new AuthFailureException(401, "Invalid Challenge", "Two-factor challenge is invalid or already consumed.");
            }

            var user = await _authRepository
                .GetUserCredentialByIdAsync(verifyResult.UserId, cancellationToken)
                .ConfigureAwait(false);

            if (user is null || !user.IsActive)
            {
                throw new AuthFailureException(403, "Account Disabled", "Your account is currently deactivated.");
            }

            if (user.LockoutEndUtc.HasValue && user.LockoutEndUtc.Value > utcNow)
            {
                throw new AuthFailureException(423, "Account Locked", "Your account is currently locked.");
            }

            return await IssueSessionAsync(user, deviceInfo, ipAddress, userAgent, utcNow, cancellationToken)
                .ConfigureAwait(false);
        }

        private async Task<AuthSessionResponseDto> IssueSessionAsync(
            AuthUserCredentialRecord user,
            string? deviceInfo,
            string? ipAddress,
            string? userAgent,
            DateTimeOffset utcNow,
            CancellationToken cancellationToken)
        {
            var maxAttempts = _policy.MaxFailedAttempts > 0 ? _policy.MaxFailedAttempts : 5;
            var lockoutMinutes = _policy.LockoutMinutes > 0 ? _policy.LockoutMinutes : 15;

            await _authRepository.RecordLoginOutcomeAsync(
                user.UserId,
                user.Username,
                true,
                null,
                maxAttempts,
                lockoutMinutes,
                ipAddress,
                userAgent,
                false,
                cancellationToken).ConfigureAwait(false);

            var sessionId = _jwtTokenService.GenerateOpaqueIdentifier();
            var refreshToken = _jwtTokenService.GenerateRefreshToken();
            var refreshTokenHash = _jwtTokenService.HashToken(refreshToken);
            var refreshDays = _jwtOptions.RefreshTokenDays > 0 ? _jwtOptions.RefreshTokenDays : 7;
            var refreshExpiresAtUtc = utcNow.AddDays(refreshDays);

            var issuedAccess = _jwtTokenService.GenerateAccessToken(BuildJwtDescriptor(user, sessionId), utcNow);

            await _authRepository.CreateSessionAsync(
                sessionId,
                user.UserId,
                refreshTokenHash,
                issuedAccess.ExpiresAtUtc.UtcDateTime,
                refreshExpiresAtUtc.UtcDateTime,
                deviceInfo,
                ipAddress,
                cancellationToken).ConfigureAwait(false);

            await TryAuditAsync(
                user.UserId,
                "LOGIN_SUCCESS",
                "auth.UserSessions",
                sessionId,
                new { user.Username, DeviceInfo = deviceInfo },
                ipAddress,
                cancellationToken).ConfigureAwait(false);

            return new AuthSessionResponseDto
            {
                SessionId = sessionId,
                AccessToken = issuedAccess.Token,
                RefreshToken = refreshToken,
                AccessTokenExpiresAtUtc = issuedAccess.ExpiresAtUtc,
                RefreshTokenExpiresAtUtc = refreshExpiresAtUtc,
                UserId = user.UserId,
                Username = user.Username,
                FullName = user.FullName,
                RoleCodes = user.RoleCodes.ToList(),
                RequiresPasswordChange = user.MustChangePassword,
                RequiresTwoFactor = false
            };
        }

        private bool RequiresTwoFactor(AuthUserCredentialRecord user)
        {
            if (user.IsTwoFactorEnabled || user.RequiresTwoFactorByRole)
            {
                return true;
            }

            if (_policy.TwoFactorRequiredRoles is null || _policy.TwoFactorRequiredRoles.Length == 0)
            {
                return false;
            }

            return user.RoleCodes.Any(role =>
                _policy.TwoFactorRequiredRoles.Contains(role, StringComparer.OrdinalIgnoreCase));
        }

        private void ValidatePasswordStrengthOrThrow(string password, string fieldName)
        {
            var errors = _passwordHasher.ValidatePasswordPolicy(password);
            if (errors.Count == 0)
            {
                return;
            }

            throw new AuthFailureException(
                400,
                "Password Policy Violation",
                string.Join(" ", errors),
                new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                {
                    [fieldName] = errors.ToArray()
                });
        }

        private static JwtTokenUserDescriptor BuildJwtDescriptor(AuthUserCredentialRecord user, string sessionId)
        {
            return new JwtTokenUserDescriptor
            {
                UserId = user.UserId,
                Username = user.Username,
                Email = user.Email,
                FullName = user.FullName,
                SessionId = sessionId,
                DepartmentId = user.DepartmentId,
                StudentId = user.StudentId,
                FacultyId = user.FacultyId,
                WardStudentIds = user.WardStudentIds,
                RoleCodes = user.RoleCodes,
                PermissionCodes = user.PermissionCodes
            };
        }

        private static IReadOnlyList<MenuItemDto> BuildMenuTree(IReadOnlyList<MenuItemDto> flatItems)
        {
            if (flatItems is null || flatItems.Count == 0)
            {
                return Array.Empty<MenuItemDto>();
            }

            var ordered = flatItems
                .OrderBy(m => m.DisplayOrder)
                .ThenBy(m => m.MenuItemId)
                .Select(m => new MenuItemDto
                {
                    MenuItemId = m.MenuItemId,
                    ParentMenuItemId = m.ParentMenuItemId,
                    ModuleCode = m.ModuleCode,
                    Title = m.Title,
                    IconSvgKey = m.IconSvgKey,
                    AreaName = m.AreaName,
                    ControllerName = m.ControllerName,
                    ActionName = m.ActionName,
                    RouteUrl = m.RouteUrl,
                    DisplayOrder = m.DisplayOrder,
                    Children = new List<MenuItemDto>()
                })
                .ToList();

            var byId = ordered.ToDictionary(m => m.MenuItemId);
            var roots = new List<MenuItemDto>();

            foreach (var item in ordered)
            {
                if (item.ParentMenuItemId.HasValue && byId.TryGetValue(item.ParentMenuItemId.Value, out var parent))
                {
                    parent.Children.Add(item);
                }
                else
                {
                    roots.Add(item);
                }
            }

            return roots;
        }

        private async Task TryAuditAsync(
            long? userId,
            string action,
            string entityName,
            object entityId,
            object payload,
            string? ipAddress,
            CancellationToken cancellationToken)
        {
            if (_auditService is null)
            {
                return;
            }

            await _auditService.WriteAsync(
                new AuditLogWriteRequest
                {
                    UserId = userId,
                    Action = action,
                    EntityName = entityName,
                    EntityId = Convert.ToString(entityId, CultureInfo.InvariantCulture) ?? string.Empty,
                    NewValuesJson = JsonSerializer.Serialize(payload),
                    IpAddress = ipAddress
                },
                cancellationToken).ConfigureAwait(false);
        }

        private async Task TryEnqueueOtpNotificationAsync(
            string jobType,
            string recipient,
            string subject,
            object payload,
            CancellationToken cancellationToken)
        {
            if (_notificationDispatcher is null || string.IsNullOrWhiteSpace(recipient))
            {
                return;
            }

            await _notificationDispatcher.EnqueueAsync(
                new NotificationDispatchRequest
                {
                    JobType = jobType,
                    Channel = "EMAIL",
                    Recipient = recipient,
                    Subject = subject,
                    PayloadJson = JsonSerializer.Serialize(payload)
                },
                cancellationToken).ConfigureAwait(false);
        }
    }
}
