// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: Authentication, session lifecycle, RBAC user/role admin, and menu service abstraction.

using CMS.Models.Auth;
using CMS.Models.Common;

namespace CMS.Business.Auth
{
    public interface IAuthService
    {
        Task<AuthSessionResponseDto> LoginAsync(
            LoginRequestDto request,
            string? ipAddress,
            string? userAgent,
            CancellationToken cancellationToken = default);

        Task<AuthSessionResponseDto> VerifyTwoFactorAsync(
            VerifyTwoFactorRequestDto request,
            string? ipAddress,
            string? userAgent,
            CancellationToken cancellationToken = default);

        Task<AuthSessionResponseDto> RefreshTokenAsync(
            RefreshTokenRequestDto request,
            string? ipAddress,
            CancellationToken cancellationToken = default);

        Task LogoutAsync(
            string? sessionId,
            long? actorUserId,
            string? ipAddress,
            CancellationToken cancellationToken = default);

        Task<ForgotPasswordResponseDto> ForgotPasswordAsync(
            ForgotPasswordRequestDto request,
            string? ipAddress,
            CancellationToken cancellationToken = default);

        Task ResetPasswordAsync(
            ResetPasswordRequestDto request,
            string? ipAddress,
            CancellationToken cancellationToken = default);

        Task ChangePasswordAsync(
            long userId,
            ChangePasswordRequestDto request,
            string? ipAddress,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<MenuItemDto>> GetMenuForUserAsync(
            long userId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<UserSessionDto>> ListUserSessionsAsync(
            long userId,
            string? currentSessionId,
            CancellationToken cancellationToken = default);

        Task RevokeSessionAsync(
            long actorUserId,
            bool isAdmin,
            string sessionId,
            string? ipAddress,
            CancellationToken cancellationToken = default);

        Task<int> RevokeAllSessionsAsync(
            long userId,
            string? exceptSessionId,
            string? ipAddress,
            CancellationToken cancellationToken = default);

        Task<PagedResult<LoginHistoryDto>> ListLoginHistoryAsync(
            long? targetUserId,
            long actorUserId,
            bool isAdmin,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default);

        Task<PagedResult<UserSummaryDto>> ListUsersAsync(
            UserSearchRequestDto request,
            CancellationToken cancellationToken = default);

        Task<UserSummaryDto> GetUserByIdAsync(
            long userId,
            CancellationToken cancellationToken = default);

        Task<long> UpsertUserAsync(
            UpsertUserRequestDto request,
            long actorUserId,
            string? ipAddress,
            CancellationToken cancellationToken = default);

        Task SetUserStatusAsync(
            long userId,
            SetUserStatusRequestDto request,
            long actorUserId,
            string? ipAddress,
            CancellationToken cancellationToken = default);

        Task<AdminResetPasswordResponseDto> AdminResetPasswordAsync(
            long userId,
            AdminResetPasswordRequestDto request,
            long actorUserId,
            string? ipAddress,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<RoleSummaryDto>> ListRolesAsync(
            CancellationToken cancellationToken = default);
    }
}
