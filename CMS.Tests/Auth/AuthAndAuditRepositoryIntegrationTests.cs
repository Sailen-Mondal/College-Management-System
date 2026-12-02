// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: LocalDB integration tests verifying auth/audit stored procedures and seeded demo accounts against CMS_Dev.

using CMS.Business.Audit;
using CMS.Business.Auth;
using CMS.Business.Common;
using CMS.DataAccess.Audit;
using CMS.DataAccess.Auth;
using CMS.DataAccess.Core;
using CMS.Models.Audit;
using CMS.Models.Auth;
using CMS.Models.Common;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using Xunit;

namespace CMS.Tests.Auth
{
    public sealed class AuthAndAuditRepositoryIntegrationTests
    {
        private const string LocalDbConnectionString =
            "Server=(localdb)\\MSSQLLocalDB;Database=CMS_Dev;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=True;";

        [Fact]
        public async Task SeededUsersMenusRolesAndPasswordHash_VerifyAgainstLocalDb()
        {
            var sqlHelper = new SqlHelper(Options.Create(new DatabaseOptions { DefaultConnection = LocalDbConnectionString }));
            var authRepo = new SqlAuthRepository(sqlHelper);
            var hasher = new Pbkdf2PasswordHasher();

            var admin = await authRepo.GetUserByLoginAsync("admin.rahul");
            Assert.NotNull(admin);
            Assert.True(admin.IsActive);
            Assert.True(admin.RequiresTwoFactorByRole);
            Assert.Contains(SecurityConstants.SUPER_ADMIN, admin.RoleCodes);
            Assert.True(hasher.VerifyPassword("CmsDemo@2026!", admin.PasswordHash, admin.PasswordSalt));

            var faculty = await authRepo.GetUserByLoginAsync("faculty.amit");
            Assert.NotNull(faculty);
            Assert.False(faculty.RequiresTwoFactorByRole);
            Assert.True(hasher.VerifyPassword("CmsDemo@2026!", faculty.PasswordHash, faculty.PasswordSalt));

            var adminMenu = await authRepo.GetMenuByUserAsync(admin.UserId);
            Assert.True(adminMenu.Count >= 15);

            var student = await authRepo.GetUserByLoginAsync("student.sneha");
            Assert.NotNull(student);
            var studentMenu = await authRepo.GetMenuByUserAsync(student.UserId);
            Assert.Contains(studentMenu, m => m.ModuleCode == "POR");
            Assert.DoesNotContain(studentMenu, m => m.ModuleCode == "AUTH");

            var roles = await authRepo.ListRolesAsync();
            Assert.Equal(11, roles.Count);
            Assert.Contains(roles, r => r.RoleCode == SecurityConstants.SUPER_ADMIN && r.RequiresTwoFactor && r.Permissions.Count > 0);
        }

        [Fact]
        public async Task EndToEndAuthLifecycleAndAuditSearch_ExecuteCleanlyAgainstLocalDb()
        {
            var sqlHelper = new SqlHelper(Options.Create(new DatabaseOptions { DefaultConnection = LocalDbConnectionString }));
            var authRepo = new SqlAuthRepository(sqlHelper);
            var auditRepo = new SqlAuditRepository(sqlHelper);
            var hasher = new Pbkdf2PasswordHasher();
            var jwtService = new JwtTokenService(Options.Create(new JwtOptions
            {
                Issuer = "CMS.Api",
                Audience = "CMS.Web",
                SigningKey = JwtOptions.NonProdFallbackSigningKey,
                AccessTokenMinutes = 20,
                RefreshTokenDays = 7
            }));
            var auditService = new SqlAuditService(auditRepo);
            var auditQuery = new AuditQueryService(auditRepo);
            var authService = new AuthService(
                authRepo,
                hasher,
                jwtService,
                Options.Create(new JwtOptions
                {
                    Issuer = "CMS.Api",
                    Audience = "CMS.Web",
                    SigningKey = JwtOptions.NonProdFallbackSigningKey,
                    AccessTokenMinutes = 20,
                    RefreshTokenDays = 7
                }),
                Options.Create(new AuthPolicyOptions { ExposeDevOtpPreview = true }),
                auditService);

            var suffix = Guid.NewGuid().ToString("N")[..8];
            var testUsername = $"it_auth_{suffix}";
            var correlationId = $"it-corr-{suffix}";
            long? createdUserId = null;

            try
            {
                createdUserId = await authService.UpsertUserAsync(
                    new UpsertUserRequestDto
                    {
                        Username = testUsername,
                        Email = $"{testUsername}@vitmkolkata.edu.in",
                        FullName = "Integration Test User",
                        InitialPassword = "FirstPass@2026!",
                        IsActive = true,
                        MustChangePassword = false,
                        IsTwoFactorEnabled = false,
                        RoleCodes = new List<string> { SecurityConstants.FACULTY }
                    },
                    1L,
                    "127.0.0.1");

                Assert.True(createdUserId > 0);

                // Verify 5-attempt lockout and admin unlock.
                for (var attempt = 1; attempt <= 4; attempt++)
                {
                    var fail = await Assert.ThrowsAsync<AuthFailureException>(() =>
                        authService.LoginAsync(new LoginRequestDto { UsernameOrEmail = testUsername, Password = "Wrong@Password!" }, "127.0.0.1", "IntegrationTest"));
                    Assert.Equal(401, fail.StatusCode);
                }

                var locked = await Assert.ThrowsAsync<AuthFailureException>(() =>
                    authService.LoginAsync(new LoginRequestDto { UsernameOrEmail = testUsername, Password = "Wrong@Password!" }, "127.0.0.1", "IntegrationTest"));
                Assert.Equal(423, locked.StatusCode);

                await authService.SetUserStatusAsync(createdUserId.Value, new SetUserStatusRequestDto { IsActive = true, UnlockAccount = true }, 1L, "127.0.0.1");

                // Login -> Refresh rotation -> 15s grace window -> Session listing & revoke.
                var session = await authService.LoginAsync(
                    new LoginRequestDto { UsernameOrEmail = testUsername, Password = "FirstPass@2026!", DeviceInfo = "xUnit" },
                    "127.0.0.1",
                    "IntegrationTest");
                Assert.False(string.IsNullOrWhiteSpace(session.AccessToken));

                var rotated = await authService.RefreshTokenAsync(
                    new RefreshTokenRequestDto { SessionId = session.SessionId, RefreshToken = session.RefreshToken },
                    "127.0.0.1");
                Assert.NotEqual(session.RefreshToken, rotated.RefreshToken);

                var grace = await authService.RefreshTokenAsync(
                    new RefreshTokenRequestDto { SessionId = session.SessionId, RefreshToken = session.RefreshToken },
                    "127.0.0.1");
                Assert.False(string.IsNullOrWhiteSpace(grace.AccessToken));

                var activeSessions = await authService.ListUserSessionsAsync(createdUserId.Value, session.SessionId);
                Assert.Single(activeSessions);
                Assert.True(activeSessions[0].IsCurrentSession);

                await authService.LogoutAsync(session.SessionId, createdUserId.Value, "127.0.0.1");

                // Verify audit write + search by CorrelationId.
                await auditService.WriteAsync(new AuditLogWriteRequest
                {
                    UserId = createdUserId.Value,
                    Action = "IT_VERIFY",
                    EntityName = "auth.Users",
                    EntityId = createdUserId.Value.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    NewValuesJson = "{\"verified\":true}",
                    CorrelationId = correlationId
                });

                var auditResults = await auditQuery.SearchAsync(new AuditLogSearchRequestDto
                {
                    CorrelationId = correlationId,
                    PageNumber = 1,
                    PageSize = 10
                });

                Assert.Single(auditResults.Items);
                Assert.Equal("IT_VERIFY", auditResults.Items[0].Action);
            }
            finally
            {
                if (createdUserId.HasValue && createdUserId.Value > 0)
                {
                    await CleanupTestRecordsAsync(createdUserId.Value, testUsername, correlationId);
                }
            }
        }

        private static async Task CleanupTestRecordsAsync(long userId, string username, string correlationId)
        {
            await using var connection = new SqlConnection(LocalDbConnectionString);
            await connection.OpenAsync();

            await using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                DELETE FROM [auth].[LoginHistory] WHERE [UserId] = @UserId OR [UsernameAttempted] = @Username;
                DELETE FROM [auth].[TwoFactorChallenges] WHERE [UserId] = @UserId;
                DELETE FROM [auth].[PasswordResetTokens] WHERE [UserId] = @UserId;
                DELETE FROM [auth].[UserSessions] WHERE [UserId] = @UserId;
                DELETE FROM [auth].[UserRoles] WHERE [UserId] = @UserId;
                DELETE FROM [auth].[Users] WHERE [UserId] = @UserId;
                DELETE FROM [audit].[AuditLog] WHERE [CorrelationId] = @CorrelationId OR ([EntityName] = N'auth.Users' AND [EntityId] = CAST(@UserId AS NVARCHAR(64)));";
            cmd.Parameters.AddWithValue("@UserId", userId);
            cmd.Parameters.AddWithValue("@Username", username);
            cmd.Parameters.AddWithValue("@CorrelationId", correlationId);
            await cmd.ExecuteNonQueryAsync();
        }
    }
}
