// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: Auth and RBAC data-access contract wrapping auth.usp_AUTH_* stored procedures.

using CMS.Models.Auth;
using CMS.Models.Common;

namespace CMS.DataAccess.Auth
{
    public interface IAuthRepository
    {
        Task<AuthUserCredentialRecord?> GetUserByLoginAsync(
            string usernameOrEmail,
            CancellationToken cancellationToken = default);

        Task<AuthUserCredentialRecord?> GetUserCredentialByIdAsync(
            long userId,
            CancellationToken cancellationToken = default);

        Task<LoginOutcomeRecord> RecordLoginOutcomeAsync(
            long? userId,
            string usernameAttempted,
            bool isSuccess,
            string? failureReason,
            int maxFailedAttempts,
            int lockoutMinutes,
            string? ipAddress,
            string? userAgent,
            bool incrementFailedCounter = true,
            CancellationToken cancellationToken = default);

        Task CreateSessionAsync(
            string sessionId,
            long userId,
            string refreshTokenHash,
            DateTime accessTokenExpiresAtUtc,
            DateTime refreshTokenExpiresAtUtc,
            string? deviceInfo,
            string? ipAddress,
            CancellationToken cancellationToken = default);

        Task<AuthSessionRecord?> GetSessionByIdAsync(
            string sessionId,
            CancellationToken cancellationToken = default);

        Task<SessionRotateResultRecord> RotateSessionAsync(
            string sessionId,
            string presentedRefreshTokenHash,
            string newRefreshTokenHash,
            DateTime newAccessTokenExpiresAtUtc,
            DateTime newRefreshTokenExpiresAtUtc,
            int graceSeconds,
            CancellationToken cancellationToken = default);

        Task<int> RevokeSessionAsync(
            string sessionId,
            long? userId = null,
            CancellationToken cancellationToken = default);

        Task<int> RevokeAllSessionsByUserAsync(
            long userId,
            string? excludeSessionId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<UserSessionDto>> ListSessionsByUserAsync(
            long userId,
            bool activeOnly = true,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<MenuItemDto>> GetMenuByUserAsync(
            long userId,
            CancellationToken cancellationToken = default);

        Task<PagedResult<UserSummaryDto>> ListUsersAsync(
            UserSearchRequestDto request,
            CancellationToken cancellationToken = default);

        Task<long> UpsertUserAsync(
            UpsertUserRequestDto request,
            string? passwordHash,
            string? passwordSalt,
            CancellationToken cancellationToken = default);

        Task<int> SetUserStatusAsync(
            long userId,
            bool? isActive,
            bool unlockAccount,
            bool? mustChangePassword = null,
            CancellationToken cancellationToken = default);

        Task<int> ChangePasswordAsync(
            long userId,
            string newPasswordHash,
            string newPasswordSalt,
            bool mustChangePassword,
            bool revokeOtherSessions = false,
            string? currentSessionId = null,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<RoleSummaryDto>> ListRolesAsync(
            bool activeOnly = true,
            CancellationToken cancellationToken = default);

        Task<long> CreatePasswordResetTokenAsync(
            long userId,
            string otpHash,
            DateTime expiresAtUtc,
            CancellationToken cancellationToken = default);

        Task<PasswordResetConsumeResultRecord> ConsumePasswordResetTokenAsync(
            long userId,
            string otpHash,
            string newPasswordHash,
            string newPasswordSalt,
            CancellationToken cancellationToken = default);

        Task CreateTwoFactorChallengeAsync(
            string challengeId,
            long userId,
            string otpHash,
            string purpose,
            DateTime expiresAtUtc,
            CancellationToken cancellationToken = default);

        Task<TwoFactorVerifyResultRecord> VerifyTwoFactorChallengeAsync(
            string challengeId,
            string otpHash,
            int maxAttempts,
            CancellationToken cancellationToken = default);

        Task<PagedResult<LoginHistoryDto>> ListLoginHistoryAsync(
            long? userId,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default);
    }
}
