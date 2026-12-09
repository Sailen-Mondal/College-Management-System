// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: ADO.NET repository executing auth.usp_AUTH_* stored procedures via ISqlHelper.

using System.Data;
using CMS.DataAccess.Core;
using CMS.Models.Auth;
using CMS.Models.Common;
using Microsoft.Data.SqlClient;

namespace CMS.DataAccess.Auth
{
    public sealed class SqlAuthRepository : IAuthRepository
    {
        private readonly ISqlHelper _sqlHelper;

        public SqlAuthRepository(ISqlHelper sqlHelper)
        {
            ArgumentNullException.ThrowIfNull(sqlHelper);
            _sqlHelper = sqlHelper;
        }

        public Task<AuthUserCredentialRecord?> GetUserByLoginAsync(
            string usernameOrEmail,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputString("@UsernameOrEmail", usernameOrEmail, 256)
            };

            return _sqlHelper.ExecuteSingleAsync(
                "auth.usp_AUTH_User_GetByLogin",
                MapUserCredentialRecord,
                parameters,
                cancellationToken);
        }

        public Task<AuthUserCredentialRecord?> GetUserCredentialByIdAsync(
            long userId,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@UserId", userId)
            };

            return _sqlHelper.ExecuteSingleAsync(
                "auth.usp_AUTH_User_GetById",
                MapUserCredentialRecord,
                parameters,
                cancellationToken);
        }

        public async Task<LoginOutcomeRecord> RecordLoginOutcomeAsync(
            long? userId,
            string usernameAttempted,
            bool isSuccess,
            string? failureReason,
            int maxFailedAttempts,
            int lockoutMinutes,
            string? ipAddress,
            string? userAgent,
            bool incrementFailedCounter = true,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@UserId", userId),
                SqlParameterHelper.InputString("@UsernameAttempted", usernameAttempted, 150),
                SqlParameterHelper.InputBool("@IsSuccess", isSuccess),
                SqlParameterHelper.InputString("@FailureReason", failureReason, 200),
                SqlParameterHelper.InputString("@IpAddress", ipAddress, 45),
                SqlParameterHelper.InputString("@UserAgent", userAgent, 256),
                SqlParameterHelper.InputInt("@MaxFailedAttempts", maxFailedAttempts),
                SqlParameterHelper.InputInt("@LockoutMinutes", lockoutMinutes),
                SqlParameterHelper.InputBool("@IncrementFailedCounter", incrementFailedCounter)
            };

            var result = await _sqlHelper.ExecuteSingleAsync(
                "auth.usp_AUTH_User_RecordLoginOutcome",
                static reader => new LoginOutcomeRecord
                {
                    FailedLoginCount = reader.GetInt32(reader.GetOrdinal("FailedLoginCount")),
                    LockoutEndUtc = GetNullableDateTimeOffset(reader, "LockoutEndUtc"),
                    LoginHistoryId = reader.GetInt64(reader.GetOrdinal("LoginHistoryId"))
                },
                parameters,
                cancellationToken).ConfigureAwait(false);

            return result ?? new LoginOutcomeRecord();
        }

        public async Task CreateSessionAsync(
            string sessionId,
            long userId,
            string refreshTokenHash,
            DateTime accessTokenExpiresAtUtc,
            DateTime refreshTokenExpiresAtUtc,
            string? deviceInfo,
            string? ipAddress,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputString("@SessionId", sessionId, 64),
                SqlParameterHelper.InputBigInt("@UserId", userId),
                SqlParameterHelper.InputString("@RefreshTokenHash", refreshTokenHash, 256),
                SqlParameterHelper.InputDateTime2("@AccessTokenExpiresAtUtc", accessTokenExpiresAtUtc, scale: 3),
                SqlParameterHelper.InputDateTime2("@RefreshTokenExpiresAtUtc", refreshTokenExpiresAtUtc, scale: 3),
                SqlParameterHelper.InputString("@DeviceInfo", deviceInfo, 256),
                SqlParameterHelper.InputString("@IpAddress", ipAddress, 45)
            };

            await _sqlHelper.ExecuteNonQueryAsync(
                "auth.usp_AUTH_Session_Create",
                parameters,
                cancellationToken).ConfigureAwait(false);
        }

        public Task<AuthSessionRecord?> GetSessionByIdAsync(
            string sessionId,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputString("@SessionId", sessionId, 64)
            };

            return _sqlHelper.ExecuteSingleAsync(
                "auth.usp_AUTH_Session_GetById",
                static reader => new AuthSessionRecord
                {
                    SessionId = reader.GetString(reader.GetOrdinal("SessionId")),
                    UserId = reader.GetInt64(reader.GetOrdinal("UserId")),
                    RefreshTokenHash = reader.GetString(reader.GetOrdinal("RefreshTokenHash")),
                    PreviousRefreshTokenHash = GetNullableString(reader, "PreviousRefreshTokenHash"),
                    PreviousTokenGraceUntilUtc = GetNullableDateTimeOffset(reader, "PreviousTokenGraceUntilUtc"),
                    AccessTokenExpiresAtUtc = GetRequiredDateTimeOffset(reader, "AccessTokenExpiresAtUtc"),
                    RefreshTokenExpiresAtUtc = GetRequiredDateTimeOffset(reader, "RefreshTokenExpiresAtUtc"),
                    DeviceInfo = GetNullableString(reader, "DeviceInfo"),
                    IpAddress = GetNullableString(reader, "IpAddress"),
                    IsRevoked = reader.GetBoolean(reader.GetOrdinal("IsRevoked")),
                    RevokedAtUtc = GetNullableDateTimeOffset(reader, "RevokedAtUtc"),
                    CreatedAtUtc = GetRequiredDateTimeOffset(reader, "CreatedAtUtc"),
                    LastActivityAtUtc = GetRequiredDateTimeOffset(reader, "LastActivityAtUtc")
                },
                parameters,
                cancellationToken);
        }

        public async Task<SessionRotateResultRecord> RotateSessionAsync(
            string sessionId,
            string presentedRefreshTokenHash,
            string newRefreshTokenHash,
            DateTime newAccessTokenExpiresAtUtc,
            DateTime newRefreshTokenExpiresAtUtc,
            int graceSeconds,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputString("@SessionId", sessionId, 64),
                SqlParameterHelper.InputString("@PresentedRefreshTokenHash", presentedRefreshTokenHash, 256),
                SqlParameterHelper.InputString("@NewRefreshTokenHash", newRefreshTokenHash, 256),
                SqlParameterHelper.InputDateTime2("@NewAccessTokenExpiresAtUtc", newAccessTokenExpiresAtUtc, scale: 3),
                SqlParameterHelper.InputDateTime2("@NewRefreshTokenExpiresAtUtc", newRefreshTokenExpiresAtUtc, scale: 3),
                SqlParameterHelper.InputInt("@GraceWindowSeconds", graceSeconds)
            };

            var result = await _sqlHelper.ExecuteSingleAsync(
                "auth.usp_AUTH_Session_Rotate",
                static reader => new SessionRotateResultRecord
                {
                    RotationStatus = reader.GetString(reader.GetOrdinal("RotationStatus")),
                    SessionId = reader.GetString(reader.GetOrdinal("SessionId")),
                    UserId = GetNullableInt64(reader, "UserId") ?? 0,
                    AccessTokenExpiresAtUtc = GetNullableDateTimeOffset(reader, "AccessTokenExpiresAtUtc"),
                    RefreshTokenExpiresAtUtc = GetNullableDateTimeOffset(reader, "RefreshTokenExpiresAtUtc"),
                    PreviousTokenGraceUntilUtc = GetNullableDateTimeOffset(reader, "PreviousTokenGraceUntilUtc")
                },
                parameters,
                cancellationToken).ConfigureAwait(false);

            return result ?? new SessionRotateResultRecord { RotationStatus = "NotFound", SessionId = sessionId };
        }

        public Task<int> RevokeSessionAsync(
            string sessionId,
            long? userId = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputString("@SessionId", sessionId, 64),
                SqlParameterHelper.InputBigInt("@UserId", userId)
            };

            return _sqlHelper.ExecuteScalarAsync<int>(
                "auth.usp_AUTH_Session_Revoke",
                parameters,
                cancellationToken);
        }

        public Task<int> RevokeAllSessionsByUserAsync(
            long userId,
            string? excludeSessionId,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@UserId", userId),
                SqlParameterHelper.InputString("@ExcludeSessionId", NormalizeFilter(excludeSessionId), 64)
            };

            return _sqlHelper.ExecuteScalarAsync<int>(
                "auth.usp_AUTH_Session_RevokeAllByUser",
                parameters,
                cancellationToken);
        }

        public Task<IReadOnlyList<UserSessionDto>> ListSessionsByUserAsync(
            long userId,
            bool activeOnly = true,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@UserId", userId),
                SqlParameterHelper.InputBool("@ActiveOnly", activeOnly)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "auth.usp_AUTH_Session_ListByUser",
                static reader => new UserSessionDto
                {
                    SessionId = reader.GetString(reader.GetOrdinal("SessionId")),
                    UserId = reader.GetInt64(reader.GetOrdinal("UserId")),
                    AccessTokenExpiresAtUtc = GetRequiredDateTimeOffset(reader, "AccessTokenExpiresAtUtc"),
                    RefreshTokenExpiresAtUtc = GetRequiredDateTimeOffset(reader, "RefreshTokenExpiresAtUtc"),
                    DeviceInfo = GetNullableString(reader, "DeviceInfo"),
                    IpAddress = GetNullableString(reader, "IpAddress"),
                    IsRevoked = reader.GetBoolean(reader.GetOrdinal("IsRevoked")),
                    RevokedAtUtc = GetNullableDateTimeOffset(reader, "RevokedAtUtc"),
                    CreatedAtUtc = GetRequiredDateTimeOffset(reader, "CreatedAtUtc"),
                    LastActivityAtUtc = GetRequiredDateTimeOffset(reader, "LastActivityAtUtc")
                },
                parameters,
                cancellationToken);
        }

        public Task<IReadOnlyList<MenuItemDto>> GetMenuByUserAsync(
            long userId,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@UserId", userId)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "auth.usp_AUTH_Menu_GetByUser",
                static reader => new MenuItemDto
                {
                    MenuItemId = reader.GetInt32(reader.GetOrdinal("MenuItemId")),
                    ParentMenuItemId = GetNullableInt32(reader, "ParentMenuItemId"),
                    ModuleCode = reader.GetString(reader.GetOrdinal("ModuleCode")),
                    Title = reader.GetString(reader.GetOrdinal("Title")),
                    IconSvgKey = GetNullableString(reader, "IconSvgKey"),
                    AreaName = GetNullableString(reader, "AreaName"),
                    ControllerName = GetNullableString(reader, "ControllerName"),
                    ActionName = GetNullableString(reader, "ActionName"),
                    RouteUrl = GetNullableString(reader, "RouteUrl"),
                    DisplayOrder = reader.GetInt32(reader.GetOrdinal("DisplayOrder"))
                },
                parameters,
                cancellationToken);
        }

        public Task<PagedResult<UserSummaryDto>> ListUsersAsync(
            UserSearchRequestDto request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            request.Normalize(200);

            var parameters = new[]
            {
                SqlParameterHelper.InputString("@SearchTerm", NormalizeFilter(request.SearchTerm), 100),
                SqlParameterHelper.InputString("@RoleCode", NormalizeFilter(request.RoleCode)?.ToUpperInvariant(), 64),
                SqlParameterHelper.InputBool("@IsActive", request.IsActive),
                SqlParameterHelper.InputInt("@PageNumber", request.PageNumber),
                SqlParameterHelper.InputInt("@PageSize", request.PageSize)
            };

            return _sqlHelper.ExecutePagedAsync(
                "auth.usp_AUTH_User_List",
                static reader => new UserSummaryDto
                {
                    UserId = reader.GetInt64(reader.GetOrdinal("UserId")),
                    Username = reader.GetString(reader.GetOrdinal("Username")),
                    Email = reader.GetString(reader.GetOrdinal("Email")),
                    FullName = reader.GetString(reader.GetOrdinal("FullName")),
                    DepartmentId = GetNullableInt64(reader, "DepartmentId"),
                    StudentId = GetNullableInt64(reader, "StudentId"),
                    FacultyId = GetNullableInt64(reader, "FacultyId"),
                    IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                    MustChangePassword = reader.GetBoolean(reader.GetOrdinal("MustChangePassword")),
                    IsTwoFactorEnabled = reader.GetBoolean(reader.GetOrdinal("IsTwoFactorEnabled")),
                    FailedLoginCount = reader.GetInt32(reader.GetOrdinal("FailedLoginCount")),
                    LockoutEndUtc = GetNullableDateTimeOffset(reader, "LockoutEndUtc"),
                    LastLoginAtUtc = GetNullableDateTimeOffset(reader, "LastLoginAtUtc"),
                    PasswordUpdatedAtUtc = GetRequiredDateTimeOffset(reader, "PasswordUpdatedAtUtc"),
                    CreatedAtUtc = GetRequiredDateTimeOffset(reader, "CreatedAtUtc"),
                    UpdatedAtUtc = GetRequiredDateTimeOffset(reader, "UpdatedAtUtc"),
                    RoleCodes = SplitCsv(GetNullableString(reader, "RoleCodesCsv")).ToList()
                },
                parameters,
                request.PageNumber,
                request.PageSize,
                cancellationToken);
        }

        public async Task<long> UpsertUserAsync(
            UpsertUserRequestDto request,
            string? passwordHash,
            string? passwordSalt,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var targetUserId = request.UserId.HasValue && request.UserId.Value > 0 ? request.UserId : null;
            var roleCodesCsv = request.RoleCodes is { Count: > 0 }
                ? string.Join(",", request.RoleCodes.Where(r => !string.IsNullOrWhiteSpace(r)).Select(r => r.Trim().ToUpperInvariant()))
                : null;

            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@UserId", targetUserId),
                SqlParameterHelper.InputString("@Username", request.Username, 100),
                SqlParameterHelper.InputString("@Email", request.Email, 256),
                SqlParameterHelper.InputString("@FullName", request.FullName, 150),
                SqlParameterHelper.InputString("@PasswordHash", passwordHash, 512),
                SqlParameterHelper.InputString("@PasswordSalt", passwordSalt, 128),
                SqlParameterHelper.InputBigInt("@DepartmentId", request.DepartmentId),
                SqlParameterHelper.InputBigInt("@StudentId", request.StudentId),
                SqlParameterHelper.InputBigInt("@FacultyId", request.FacultyId),
                SqlParameterHelper.InputBool("@IsActive", request.IsActive),
                SqlParameterHelper.InputBool("@MustChangePassword", request.MustChangePassword),
                SqlParameterHelper.InputBool("@IsTwoFactorEnabled", request.IsTwoFactorEnabled),
                SqlParameterHelper.InputString("@RoleCodesCsv", roleCodesCsv, 500)
            };

            try
            {
                return await _sqlHelper
                    .ExecuteScalarAsync<long>("auth.usp_AUTH_User_Upsert", parameters, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (SqlException ex) when (ex.Number == 50409)
            {
                throw new InvalidOperationException(ex.Message, ex);
            }
            catch (SqlException ex) when (ex.Number == 50003)
            {
                throw new KeyNotFoundException(ex.Message, ex);
            }
            catch (SqlException ex) when (ex.Number is 50001 or 50002)
            {
                throw new ArgumentException(ex.Message, ex);
            }
        }

        public Task<int> SetUserStatusAsync(
            long userId,
            bool? isActive,
            bool unlockAccount,
            bool? mustChangePassword = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@UserId", userId),
                SqlParameterHelper.InputBool("@IsActive", isActive),
                SqlParameterHelper.InputBool("@UnlockAccount", unlockAccount),
                SqlParameterHelper.InputBool("@MustChangePassword", mustChangePassword)
            };

            return _sqlHelper.ExecuteScalarAsync<int>(
                "auth.usp_AUTH_User_SetStatus",
                parameters,
                cancellationToken);
        }

        public Task<int> ChangePasswordAsync(
            long userId,
            string newPasswordHash,
            string newPasswordSalt,
            bool mustChangePassword,
            bool revokeOtherSessions = false,
            string? currentSessionId = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@UserId", userId),
                SqlParameterHelper.InputString("@PasswordHash", newPasswordHash, 512),
                SqlParameterHelper.InputString("@PasswordSalt", newPasswordSalt, 128),
                SqlParameterHelper.InputBool("@MustChangePassword", mustChangePassword),
                SqlParameterHelper.InputBool("@RevokeOtherSessions", revokeOtherSessions),
                SqlParameterHelper.InputString("@CurrentSessionId", NormalizeFilter(currentSessionId), 64)
            };

            return _sqlHelper.ExecuteScalarAsync<int>(
                "auth.usp_AUTH_User_ChangePassword",
                parameters,
                cancellationToken);
        }

        public async Task<IReadOnlyList<RoleSummaryDto>> ListRolesAsync(
            bool activeOnly = true,
            CancellationToken cancellationToken = default)
        {
            var permParams = new[]
            {
                SqlParameterHelper.InputString("@ModuleCode", null, 32),
                SqlParameterHelper.InputBool("@ActiveOnly", activeOnly)
            };

            var permissions = await _sqlHelper.ExecuteReaderAsync(
                "auth.usp_AUTH_Permission_List",
                static reader => new PermissionSummaryDto
                {
                    PermissionId = reader.GetInt32(reader.GetOrdinal("PermissionId")),
                    PermissionCode = reader.GetString(reader.GetOrdinal("PermissionCode")),
                    ModuleCode = reader.GetString(reader.GetOrdinal("ModuleCode")),
                    Description = GetNullableString(reader, "Description"),
                    IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive"))
                },
                permParams,
                cancellationToken).ConfigureAwait(false);

            var permLookup = permissions.ToDictionary(p => p.PermissionCode, StringComparer.OrdinalIgnoreCase);

            var roleParams = new[]
            {
                SqlParameterHelper.InputBool("@ActiveOnly", activeOnly)
            };

            var rawRoles = await _sqlHelper.ExecuteReaderAsync(
                "auth.usp_AUTH_Role_List",
                static reader => new
                {
                    RoleId = reader.GetInt32(reader.GetOrdinal("RoleId")),
                    RoleCode = reader.GetString(reader.GetOrdinal("RoleCode")),
                    RoleName = reader.GetString(reader.GetOrdinal("RoleName")),
                    Description = GetNullableString(reader, "Description"),
                    RequiresTwoFactor = reader.GetBoolean(reader.GetOrdinal("RequiresTwoFactor")),
                    IsSystemRole = reader.GetBoolean(reader.GetOrdinal("IsSystemRole")),
                    IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                    PermissionCodesCsv = GetNullableString(reader, "PermissionCodesCsv")
                },
                roleParams,
                cancellationToken).ConfigureAwait(false);

            var results = new List<RoleSummaryDto>(rawRoles.Count);
            foreach (var row in rawRoles)
            {
                var rolePermissions = new List<PermissionSummaryDto>();
                foreach (var code in SplitCsv(row.PermissionCodesCsv))
                {
                    if (permLookup.TryGetValue(code, out var fullPerm))
                    {
                        rolePermissions.Add(fullPerm);
                    }
                    else
                    {
                        rolePermissions.Add(new PermissionSummaryDto
                        {
                            PermissionCode = code,
                            IsActive = true
                        });
                    }
                }

                results.Add(new RoleSummaryDto
                {
                    RoleId = row.RoleId,
                    RoleCode = row.RoleCode,
                    RoleName = row.RoleName,
                    Description = row.Description,
                    RequiresTwoFactor = row.RequiresTwoFactor,
                    IsSystemRole = row.IsSystemRole,
                    IsActive = row.IsActive,
                    Permissions = rolePermissions
                });
            }

            return results;
        }

        public Task<long> CreatePasswordResetTokenAsync(
            long userId,
            string otpHash,
            DateTime expiresAtUtc,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@UserId", userId),
                SqlParameterHelper.InputString("@OtpHash", otpHash, 256),
                SqlParameterHelper.InputDateTime2("@ExpiresAtUtc", expiresAtUtc, scale: 3)
            };

            return _sqlHelper.ExecuteScalarAsync<long>(
                "auth.usp_AUTH_PasswordReset_Create",
                parameters,
                cancellationToken);
        }

        public async Task<PasswordResetConsumeResultRecord> ConsumePasswordResetTokenAsync(
            long userId,
            string otpHash,
            string newPasswordHash,
            string newPasswordSalt,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@UserId", userId),
                SqlParameterHelper.InputString("@UsernameOrEmail", null, 256),
                SqlParameterHelper.InputString("@OtpHash", otpHash, 256),
                SqlParameterHelper.InputString("@NewPasswordHash", newPasswordHash, 512),
                SqlParameterHelper.InputString("@NewPasswordSalt", newPasswordSalt, 128)
            };

            var result = await _sqlHelper.ExecuteSingleAsync(
                "auth.usp_AUTH_PasswordReset_Consume",
                static reader => new PasswordResetConsumeResultRecord
                {
                    IsConsumed = reader.GetBoolean(reader.GetOrdinal("IsConsumed")),
                    TokenId = GetNullableInt64(reader, "TokenId") ?? 0,
                    Status = reader.GetString(reader.GetOrdinal("Status"))
                },
                parameters,
                cancellationToken).ConfigureAwait(false);

            return result ?? new PasswordResetConsumeResultRecord { IsConsumed = false, Status = "InvalidOrExpiredToken" };
        }

        public async Task CreateTwoFactorChallengeAsync(
            string challengeId,
            long userId,
            string otpHash,
            string purpose,
            DateTime expiresAtUtc,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputString("@ChallengeId", challengeId, 64),
                SqlParameterHelper.InputBigInt("@UserId", userId),
                SqlParameterHelper.InputString("@OtpHash", otpHash, 256),
                SqlParameterHelper.InputString("@Purpose", purpose, 32),
                SqlParameterHelper.InputDateTime2("@ExpiresAtUtc", expiresAtUtc, scale: 3)
            };

            await _sqlHelper.ExecuteNonQueryAsync(
                "auth.usp_AUTH_TwoFactor_Create",
                parameters,
                cancellationToken).ConfigureAwait(false);
        }

        public async Task<TwoFactorVerifyResultRecord> VerifyTwoFactorChallengeAsync(
            string challengeId,
            string otpHash,
            int maxAttempts,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputString("@ChallengeId", challengeId, 64),
                SqlParameterHelper.InputString("@OtpHash", otpHash, 256),
                SqlParameterHelper.InputInt("@MaxAttempts", maxAttempts)
            };

            var result = await _sqlHelper.ExecuteSingleAsync(
                "auth.usp_AUTH_TwoFactor_Verify",
                static reader => new TwoFactorVerifyResultRecord
                {
                    IsVerified = reader.GetBoolean(reader.GetOrdinal("IsVerified")),
                    VerificationStatus = reader.GetString(reader.GetOrdinal("VerificationStatus")),
                    ChallengeId = reader.GetString(reader.GetOrdinal("ChallengeId")),
                    UserId = GetNullableInt64(reader, "UserId") ?? 0,
                    Purpose = GetNullableString(reader, "Purpose"),
                    AttemptCount = reader.GetInt32(reader.GetOrdinal("AttemptCount"))
                },
                parameters,
                cancellationToken).ConfigureAwait(false);

            return result ?? new TwoFactorVerifyResultRecord { VerificationStatus = "NotFound", ChallengeId = challengeId };
        }

        public Task<PagedResult<LoginHistoryDto>> ListLoginHistoryAsync(
            long? userId,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            var safePage = pageNumber < 1 ? 1 : pageNumber;
            var safeSize = pageSize < 1 ? 25 : Math.Min(pageSize, 200);

            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@UserId", userId),
                SqlParameterHelper.InputString("@UsernameAttempted", null, 150),
                SqlParameterHelper.InputBool("@IsSuccess", null),
                SqlParameterHelper.InputDateTime2("@FromUtc", null, scale: 3),
                SqlParameterHelper.InputDateTime2("@ToUtc", null, scale: 3),
                SqlParameterHelper.InputInt("@PageNumber", safePage),
                SqlParameterHelper.InputInt("@PageSize", safeSize)
            };

            return _sqlHelper.ExecutePagedAsync(
                "auth.usp_AUTH_LoginHistory_List",
                static reader => new LoginHistoryDto
                {
                    LoginHistoryId = reader.GetInt64(reader.GetOrdinal("LoginHistoryId")),
                    UserId = GetNullableInt64(reader, "UserId"),
                    UsernameAttempted = reader.GetString(reader.GetOrdinal("UsernameAttempted")),
                    IsSuccess = reader.GetBoolean(reader.GetOrdinal("IsSuccess")),
                    FailureReason = GetNullableString(reader, "FailureReason"),
                    IpAddress = GetNullableString(reader, "IpAddress"),
                    UserAgent = GetNullableString(reader, "UserAgent"),
                    OccurredAtUtc = GetRequiredDateTimeOffset(reader, "OccurredAtUtc")
                },
                parameters,
                safePage,
                safeSize,
                cancellationToken);
        }

        private static AuthUserCredentialRecord MapUserCredentialRecord(SqlDataReader reader)
        {
            return new AuthUserCredentialRecord
            {
                UserId = reader.GetInt64(reader.GetOrdinal("UserId")),
                Username = reader.GetString(reader.GetOrdinal("Username")),
                Email = reader.GetString(reader.GetOrdinal("Email")),
                FullName = reader.GetString(reader.GetOrdinal("FullName")),
                PasswordHash = reader.GetString(reader.GetOrdinal("PasswordHash")),
                PasswordSalt = reader.GetString(reader.GetOrdinal("PasswordSalt")),
                DepartmentId = GetNullableInt64(reader, "DepartmentId"),
                StudentId = GetNullableInt64(reader, "StudentId"),
                FacultyId = GetNullableInt64(reader, "FacultyId"),
                IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                MustChangePassword = reader.GetBoolean(reader.GetOrdinal("MustChangePassword")),
                IsTwoFactorEnabled = reader.GetBoolean(reader.GetOrdinal("IsTwoFactorEnabled")),
                RequiresTwoFactorByRole = reader.GetBoolean(reader.GetOrdinal("RoleRequiresTwoFactor")),
                FailedLoginCount = reader.GetInt32(reader.GetOrdinal("FailedLoginCount")),
                LockoutEndUtc = GetNullableDateTimeOffset(reader, "LockoutEndUtc"),
                LastLoginAtUtc = GetNullableDateTimeOffset(reader, "LastLoginAtUtc"),
                PasswordUpdatedAtUtc = GetRequiredDateTimeOffset(reader, "PasswordUpdatedAtUtc"),
                CreatedAtUtc = GetRequiredDateTimeOffset(reader, "CreatedAtUtc"),
                UpdatedAtUtc = GetRequiredDateTimeOffset(reader, "UpdatedAtUtc"),
                RoleCodes = SplitCsv(GetNullableString(reader, "RoleCodesCsv")),
                PermissionCodes = SplitCsv(GetNullableString(reader, "PermissionCodesCsv")),
                WardStudentIds = SplitLongCsv(HasColumn(reader, "WardStudentIdsCsv") ? GetNullableString(reader, "WardStudentIdsCsv") : null)
            };
        }

        private static bool HasColumn(SqlDataReader reader, string columnName)
        {
            for (var i = 0; i < reader.FieldCount; i++)
            {
                if (string.Equals(reader.GetName(i), columnName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static long[] SplitLongCsv(string? csv)
        {
            if (string.IsNullOrWhiteSpace(csv))
            {
                return Array.Empty<long>();
            }

            var parts = csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var ids = new List<long>(parts.Length);
            foreach (var part in parts)
            {
                if (long.TryParse(part, out var id))
                {
                    ids.Add(id);
                }
            }

            return ids.ToArray();
        }

        private static string[] SplitCsv(string? csv)
        {
            if (string.IsNullOrWhiteSpace(csv))
            {
                return Array.Empty<string>();
            }

            return csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }

        private static string? NormalizeFilter(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static string? GetNullableString(SqlDataReader reader, string columnName)
        {
            var ordinal = reader.GetOrdinal(columnName);
            return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
        }

        private static int? GetNullableInt32(SqlDataReader reader, string columnName)
        {
            var ordinal = reader.GetOrdinal(columnName);
            return reader.IsDBNull(ordinal) ? null : reader.GetInt32(ordinal);
        }

        private static long? GetNullableInt64(SqlDataReader reader, string columnName)
        {
            var ordinal = reader.GetOrdinal(columnName);
            return reader.IsDBNull(ordinal) ? null : reader.GetInt64(ordinal);
        }

        private static DateTimeOffset GetRequiredDateTimeOffset(SqlDataReader reader, string columnName)
        {
            var dt = reader.GetDateTime(reader.GetOrdinal(columnName));
            return new DateTimeOffset(DateTime.SpecifyKind(dt, DateTimeKind.Utc));
        }

        private static DateTimeOffset? GetNullableDateTimeOffset(SqlDataReader reader, string columnName)
        {
            var ordinal = reader.GetOrdinal(columnName);
            if (reader.IsDBNull(ordinal))
            {
                return null;
            }

            var dt = reader.GetDateTime(ordinal);
            return new DateTimeOffset(DateTime.SpecifyKind(dt, DateTimeKind.Utc));
        }
    }
}
