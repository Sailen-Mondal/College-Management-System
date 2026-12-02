// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: WebApplicationFactory contract tests for AuthController and UsersController routes, JWT auth, and RBAC.

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CMS.Business.Auth;
using CMS.Business.Common;
using CMS.DataAccess.Audit;
using CMS.DataAccess.Auth;
using CMS.Models.Auth;
using CMS.Models.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace CMS.Tests.Auth
{
    public sealed class AuthEndpointsTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
        private readonly WebApplicationFactory<Program> _baseFactory;
        private readonly Pbkdf2PasswordHasher _hasher = new();

        public AuthEndpointsTests(WebApplicationFactory<Program> baseFactory)
        {
            _baseFactory = baseFactory;
        }

        [Fact]
        public async Task GetMyMenu_Unauthenticated_Returns401()
        {
            using var client = _baseFactory.CreateClient();
            var response = await client.GetAsync("/api/v1/auth/me/menu");
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task Login_EmptyPayload_Returns400ProblemDetailsEnvelope()
        {
            var repoMock = new Mock<IAuthRepository>(MockBehavior.Strict);
            using var factory = CreateFactory(repoMock.Object);
            using var client = factory.CreateClient();

            var response = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto());

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope<object>>(JsonOptions);
            Assert.NotNull(envelope);
            Assert.False(envelope.Success);
            Assert.NotNull(envelope.Error);
            Assert.Equal(400, envelope.Error.Status);
            Assert.True(envelope.Error.Errors.ContainsKey("usernameOrEmail"));
        }

        [Fact]
        public async Task LoginAndMenu_WithRealJwtIssuedByService_AuthenticatesAndBuildsMenu()
        {
            var hashed = _hasher.HashPassword("CmsDemo@2026!");
            var repoMock = new Mock<IAuthRepository>();

            repoMock.Setup(r => r.GetUserByLoginAsync("faculty.amit", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new AuthUserCredentialRecord
                {
                    UserId = 14,
                    Username = "faculty.amit",
                    Email = "faculty.amit@vitmkolkata.edu.in",
                    FullName = "Prof. Amit Kulkarni",
                    PasswordHash = hashed.Hash,
                    PasswordSalt = hashed.Salt,
                    IsActive = true,
                    MustChangePassword = false,
                    IsTwoFactorEnabled = false,
                    RoleCodes = new[] { SecurityConstants.FACULTY },
                    PermissionCodes = new[] { "ATT.VIEW", "ATT.MARK" }
                });

            repoMock.Setup(r => r.RecordLoginOutcomeAsync(
                    14, "faculty.amit", true, null, 5, 15, It.IsAny<string?>(), It.IsAny<string?>(), false, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new LoginOutcomeRecord { LoginHistoryId = 1 });

            repoMock.Setup(r => r.GetMenuByUserAsync(14, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new MenuItemDto { MenuItemId = 7, ModuleCode = "ATT", Title = "Attendance", RouteUrl = "/Attendance", DisplayOrder = 70 }
                });

            using var factory = CreateFactory(repoMock.Object);
            using var client = factory.CreateClient();

            var loginResponse = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto
            {
                UsernameOrEmail = "faculty.amit",
                Password = "CmsDemo@2026!"
            });

            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
            var loginEnvelope = await loginResponse.Content.ReadFromJsonAsync<ApiEnvelope<AuthSessionResponseDto>>(JsonOptions);
            Assert.NotNull(loginEnvelope?.Data);
            Assert.False(loginEnvelope.Data.RequiresTwoFactor);
            Assert.False(string.IsNullOrWhiteSpace(loginEnvelope.Data.AccessToken));

            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loginEnvelope.Data.AccessToken);
            var menuResponse = await client.GetAsync("/api/v1/auth/me/menu");

            Assert.Equal(HttpStatusCode.OK, menuResponse.StatusCode);
            var menuEnvelope = await menuResponse.Content.ReadFromJsonAsync<ApiEnvelope<List<MenuItemDto>>>(JsonOptions);
            Assert.NotNull(menuEnvelope?.Data);
            Assert.Single(menuEnvelope.Data);
            Assert.Equal("Attendance", menuEnvelope.Data[0].Title);
        }

        [Fact]
        public async Task UsersEndpoints_EnforceRoleAuthorizationAndSuperAdminEscalationGuard()
        {
            var repoMock = new Mock<IAuthRepository>();
            repoMock.Setup(r => r.ListUsersAsync(It.IsAny<UserSearchRequestDto>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PagedResult<UserSummaryDto>
                {
                    Items = new List<UserSummaryDto> { new UserSummaryDto { UserId = 1, Username = "admin.rahul" } },
                    TotalCount = 1,
                    PageNumber = 1,
                    PageSize = 25
                });

            using var factory = CreateFactory(repoMock.Object);
            using var client = factory.CreateClient();

            // Student role cannot access user management.
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(99, "student.sneha", SecurityConstants.STUDENT));
            var studentForbidden = await client.GetAsync("/api/v1/auth/users");
            Assert.Equal(HttpStatusCode.Forbidden, studentForbidden.StatusCode);

            // Registrar can list users, but cannot assign SUPER_ADMIN role.
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(3, "registrar.priya", SecurityConstants.REGISTRAR));
            var registrarOk = await client.GetAsync("/api/v1/auth/users");
            Assert.Equal(HttpStatusCode.OK, registrarOk.StatusCode);

            var escalationAttempt = await client.PostAsJsonAsync("/api/v1/auth/users", new UpsertUserRequestDto
            {
                Username = "rogue.admin",
                Email = "rogue@vitmkolkata.edu.in",
                FullName = "Rogue User",
                InitialPassword = "StrongPass@2026!",
                RoleCodes = new List<string> { SecurityConstants.SUPER_ADMIN }
            });
            Assert.Equal(HttpStatusCode.Forbidden, escalationAttempt.StatusCode);
        }

        [Fact]
        public async Task TwoFactorVerify_Refresh_AndSessionsRevokeAll_ReturnExpectedApiEnvelopes()
        {
            var hashed = _hasher.HashPassword("CmsDemo@2026!");
            var repoMock = new Mock<IAuthRepository>();
            var adminRecord = new AuthUserCredentialRecord
            {
                UserId = 1,
                Username = "admin.rahul",
                Email = "admin.rahul@vitmkolkata.edu.in",
                FullName = "Rahul Sen",
                PasswordHash = hashed.Hash,
                PasswordSalt = hashed.Salt,
                IsActive = true,
                IsTwoFactorEnabled = true,
                RequiresTwoFactorByRole = true,
                RoleCodes = new[] { SecurityConstants.SUPER_ADMIN }
            };

            string? capturedChallengeId = null;
            repoMock.Setup(r => r.GetUserByLoginAsync("admin.rahul", It.IsAny<CancellationToken>()))
                .ReturnsAsync(adminRecord);
            repoMock.Setup(r => r.GetUserCredentialByIdAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(adminRecord);
            repoMock.Setup(r => r.CreateTwoFactorChallengeAsync(
                    It.IsAny<string>(), 1, It.IsAny<string>(), "LOGIN_2FA", It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .Callback<string, long, string, string, DateTime, CancellationToken>((cid, _, _, _, _, _) => capturedChallengeId = cid)
                .Returns(Task.CompletedTask);
            repoMock.Setup(r => r.VerifyTwoFactorChallengeAsync(
                    It.IsAny<string>(), It.IsAny<string>(), 5, It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => new TwoFactorVerifyResultRecord
                {
                    IsVerified = true,
                    VerificationStatus = "Verified",
                    ChallengeId = capturedChallengeId ?? string.Empty,
                    UserId = 1,
                    AttemptCount = 1
                });
            repoMock.Setup(r => r.RecordLoginOutcomeAsync(
                    1, "admin.rahul", true, null, 5, 15, It.IsAny<string?>(), It.IsAny<string?>(), false, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new LoginOutcomeRecord { LoginHistoryId = 1 });
            repoMock.Setup(r => r.RotateSessionAsync(
                    It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), 15, It.IsAny<CancellationToken>()))
                .ReturnsAsync((string sid, string _, string _, DateTime accExp, DateTime refExp, int _, CancellationToken _) =>
                    new SessionRotateResultRecord
                    {
                        RotationStatus = "Rotated",
                        SessionId = sid,
                        UserId = 1,
                        AccessTokenExpiresAtUtc = new DateTimeOffset(accExp, TimeSpan.Zero),
                        RefreshTokenExpiresAtUtc = new DateTimeOffset(refExp, TimeSpan.Zero)
                    });
            repoMock.Setup(r => r.RevokeAllSessionsByUserAsync(1, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(2);

            using var factory = CreateFactory(repoMock.Object);
            using var client = factory.CreateClient();

            var loginResp = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto
            {
                UsernameOrEmail = "admin.rahul",
                Password = "CmsDemo@2026!"
            });
            Assert.Equal(HttpStatusCode.OK, loginResp.StatusCode);
            var loginEnv = await loginResp.Content.ReadFromJsonAsync<ApiEnvelope<AuthSessionResponseDto>>(JsonOptions);
            Assert.True(loginEnv?.Data?.RequiresTwoFactor);
            Assert.False(string.IsNullOrWhiteSpace(loginEnv?.Data?.ChallengeId));
            Assert.False(string.IsNullOrWhiteSpace(loginEnv?.Data?.DevOtpPreview));

            var verifyResp = await client.PostAsJsonAsync("/api/v1/auth/verify-otp", new VerifyTwoFactorRequestDto
            {
                ChallengeId = loginEnv!.Data!.ChallengeId!,
                OtpCode = loginEnv.Data.DevOtpPreview!
            });
            Assert.Equal(HttpStatusCode.OK, verifyResp.StatusCode);
            var verifyEnv = await verifyResp.Content.ReadFromJsonAsync<ApiEnvelope<AuthSessionResponseDto>>(JsonOptions);
            Assert.False(string.IsNullOrWhiteSpace(verifyEnv?.Data?.AccessToken));

            var refreshResp = await client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequestDto
            {
                SessionId = verifyEnv!.Data!.SessionId,
                RefreshToken = verifyEnv.Data.RefreshToken
            });
            Assert.Equal(HttpStatusCode.OK, refreshResp.StatusCode);
            var refreshEnv = await refreshResp.Content.ReadFromJsonAsync<ApiEnvelope<AuthSessionResponseDto>>(JsonOptions);
            Assert.NotEqual(verifyEnv.Data.RefreshToken, refreshEnv?.Data?.RefreshToken);

            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", refreshEnv!.Data!.AccessToken);
            var revokeAllResp = await client.PostAsync("/api/v1/auth/sessions/revoke-all", null);
            Assert.Equal(HttpStatusCode.OK, revokeAllResp.StatusCode);
            var revokeAllEnv = await revokeAllResp.Content.ReadFromJsonAsync<ApiEnvelope<int>>(JsonOptions);
            Assert.Equal(2, revokeAllEnv?.Data);
        }

        private WebApplicationFactory<Program> CreateFactory(IAuthRepository authRepository)
        {
            var auditRepoMock = new Mock<IAuditRepository>();
            auditRepoMock
                .Setup(r => r.InsertAsync(It.IsAny<AuditLogInsertDto>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(1L);

            var notificationMock = new Mock<INotificationDispatcher>();
            notificationMock
                .Setup(n => n.EnqueueAsync(It.IsAny<NotificationDispatchRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(1L);

            return _baseFactory.WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<IAuthRepository>();
                    services.AddScoped(_ => authRepository);
                    services.RemoveAll<IAuditRepository>();
                    services.AddScoped(_ => auditRepoMock.Object);
                    services.RemoveAll<INotificationDispatcher>();
                    services.AddScoped(_ => notificationMock.Object);
                });
            });
        }

        private static string CreateJwt(long userId, string username, params string[] roles)
        {
            var jwtService = new JwtTokenService(Options.Create(new JwtOptions
            {
                Issuer = "CMS.Api",
                Audience = "CMS.Web",
                SigningKey = JwtOptions.NonProdFallbackSigningKey,
                AccessTokenMinutes = 20
            }));

            return jwtService.GenerateAccessToken(new JwtTokenUserDescriptor
            {
                UserId = userId,
                Username = username,
                Email = $"{username}@vitmkolkata.edu.in",
                FullName = username,
                SessionId = "sid-contract-test",
                RoleCodes = roles
            }).Token;
        }
    }
}
