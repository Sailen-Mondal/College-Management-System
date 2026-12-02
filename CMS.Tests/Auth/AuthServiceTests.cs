// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: Unit tests for AuthService covering lockout, 2FA OTP, refresh grace, password reset, and menu tree.

using CMS.Business.Auth;
using CMS.Business.Common;
using CMS.DataAccess.Auth;
using CMS.Models.Auth;
using CMS.Models.Common;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace CMS.Tests.Auth
{
    public sealed class AuthServiceTests
    {
        private readonly Pbkdf2PasswordHasher _hasher = new();
        private readonly JwtTokenService _jwtService = new(Options.Create(new JwtOptions
        {
            Issuer = "CMS.Api",
            Audience = "CMS.Web",
            SigningKey = JwtOptions.NonProdFallbackSigningKey,
            AccessTokenMinutes = 20,
            RefreshTokenDays = 7
        }));

        [Fact]
        public async Task LoginAsync_LocksAccountOnFifthFailedAttemptAndAudits()
        {
            var hashed = _hasher.HashPassword("Correct@123");
            var repoMock = new Mock<IAuthRepository>();
            var auditMock = new Mock<IAuditService>();
            var now = new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);

            repoMock.Setup(r => r.GetUserByLoginAsync("faculty.amit", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new AuthUserCredentialRecord
                {
                    UserId = 10,
                    Username = "faculty.amit",
                    Email = "amit@cms.edu.in",
                    FullName = "Prof. Amit Kulkarni",
                    PasswordHash = hashed.Hash,
                    PasswordSalt = hashed.Salt,
                    IsActive = true,
                    RoleCodes = new[] { SecurityConstants.FACULTY }
                });

            repoMock.Setup(r => r.RecordLoginOutcomeAsync(
                    10, "faculty.amit", false, "INVALID_PASSWORD", 5, 15, It.IsAny<string?>(), It.IsAny<string?>(), true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new LoginOutcomeRecord
                {
                    FailedLoginCount = 5,
                    LockoutEndUtc = now.AddMinutes(15),
                    LoginHistoryId = 99
                });

            var service = CreateService(repoMock.Object, auditMock.Object, now);

            var ex = await Assert.ThrowsAsync<AuthFailureException>(() =>
                service.LoginAsync(new LoginRequestDto { UsernameOrEmail = "faculty.amit", Password = "Wrong@123" }, "127.0.0.1", "TestAgent"));

            Assert.Equal(423, ex.StatusCode);
            auditMock.Verify(a => a.WriteAsync(
                It.Is<AuditLogWriteRequest>(x => x.Action == "ACCOUNT_LOCKED" && x.EntityId == "10"),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Theory]
        [InlineData(SecurityConstants.SUPER_ADMIN)]
        [InlineData(SecurityConstants.ACCOUNTANT)]
        [InlineData(SecurityConstants.EXAM_CONTROLLER)]
        public async Task LoginAsync_TriggersTwoFactorChallengeForPrivilegedRolesAndCompletesOnVerify(string privilegedRole)
        {
            var hashed = _hasher.HashPassword("CmsDemo@2026!");
            var repoMock = new Mock<IAuthRepository>();
            var auditMock = new Mock<IAuditService>();
            var now = new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);
            string? capturedOtpHash = null;
            string? capturedChallengeId = null;

            var userRecord = new AuthUserCredentialRecord
            {
                UserId = 7,
                Username = "privileged.user",
                Email = "priv@cms.edu.in",
                FullName = "Privileged User",
                PasswordHash = hashed.Hash,
                PasswordSalt = hashed.Salt,
                IsActive = true,
                MustChangePassword = false,
                RequiresTwoFactorByRole = true,
                RoleCodes = new[] { privilegedRole }
            };

            repoMock.Setup(r => r.GetUserByLoginAsync("privileged.user", It.IsAny<CancellationToken>()))
                .ReturnsAsync(userRecord);
            repoMock.Setup(r => r.GetUserCredentialByIdAsync(7, It.IsAny<CancellationToken>()))
                .ReturnsAsync(userRecord);
            repoMock.Setup(r => r.CreateTwoFactorChallengeAsync(
                    It.IsAny<string>(), 7, It.IsAny<string>(), "LOGIN_2FA", It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .Callback<string, long, string, string, DateTime, CancellationToken>((cid, _, otpHash, _, _, _) =>
                {
                    capturedChallengeId = cid;
                    capturedOtpHash = otpHash;
                })
                .Returns(Task.CompletedTask);

            var service = CreateService(repoMock.Object, auditMock.Object, now, exposeDevOtp: true);

            var challengeResponse = await service.LoginAsync(
                new LoginRequestDto { UsernameOrEmail = "privileged.user", Password = "CmsDemo@2026!" },
                "127.0.0.1",
                "TestAgent");

            Assert.True(challengeResponse.RequiresTwoFactor);
            Assert.False(string.IsNullOrWhiteSpace(challengeResponse.ChallengeId));
            Assert.False(string.IsNullOrWhiteSpace(challengeResponse.DevOtpPreview));
            Assert.Equal(string.Empty, challengeResponse.AccessToken);
            Assert.Equal(capturedOtpHash, _jwtService.HashToken(challengeResponse.DevOtpPreview!));

            repoMock.Setup(r => r.VerifyTwoFactorChallengeAsync(
                    capturedChallengeId!, capturedOtpHash!, 5, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new TwoFactorVerifyResultRecord
                {
                    IsVerified = true,
                    VerificationStatus = "Verified",
                    ChallengeId = capturedChallengeId!,
                    UserId = 7,
                    AttemptCount = 1
                });

            repoMock.Setup(r => r.RecordLoginOutcomeAsync(
                    7, "privileged.user", true, null, 5, 15, "127.0.0.1", "TestAgent", false, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new LoginOutcomeRecord { LoginHistoryId = 100 });

            var sessionResponse = await service.VerifyTwoFactorAsync(
                new VerifyTwoFactorRequestDto
                {
                    ChallengeId = challengeResponse.ChallengeId!,
                    OtpCode = challengeResponse.DevOtpPreview!
                },
                "127.0.0.1",
                "TestAgent");

            Assert.False(sessionResponse.RequiresTwoFactor);
            Assert.False(string.IsNullOrWhiteSpace(sessionResponse.SessionId));
            Assert.False(string.IsNullOrWhiteSpace(sessionResponse.AccessToken));
            Assert.False(string.IsNullOrWhiteSpace(sessionResponse.RefreshToken));
        }

        [Fact]
        public async Task RefreshTokenAsync_SupportsRotationGraceWindowAndRejectsReuse()
        {
            var repoMock = new Mock<IAuthRepository>();
            var auditMock = new Mock<IAuditService>();
            var now = new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);

            var userRecord = new AuthUserCredentialRecord
            {
                UserId = 12,
                Username = "student.sneha",
                Email = "sneha@cms.edu.in",
                FullName = "Sneha Das",
                IsActive = true,
                RoleCodes = new[] { SecurityConstants.STUDENT }
            };

            repoMock.Setup(r => r.GetUserCredentialByIdAsync(12, It.IsAny<CancellationToken>()))
                .ReturnsAsync(userRecord);

            repoMock.SetupSequence(r => r.RotateSessionAsync(
                    "sess-1", It.IsAny<string>(), It.IsAny<string>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), 15, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new SessionRotateResultRecord
                {
                    RotationStatus = "Rotated",
                    SessionId = "sess-1",
                    UserId = 12,
                    RefreshTokenExpiresAtUtc = now.AddDays(7)
                })
                .ReturnsAsync(new SessionRotateResultRecord
                {
                    RotationStatus = "GraceWindowAccepted",
                    SessionId = "sess-1",
                    UserId = 12,
                    RefreshTokenExpiresAtUtc = now.AddDays(7),
                    PreviousTokenGraceUntilUtc = now.AddSeconds(15)
                })
                .ReturnsAsync(new SessionRotateResultRecord
                {
                    RotationStatus = "ReuseDetected",
                    SessionId = "sess-1",
                    UserId = 12
                });

            var service = CreateService(repoMock.Object, auditMock.Object, now);

            var rotated = await service.RefreshTokenAsync(
                new RefreshTokenRequestDto { SessionId = "sess-1", RefreshToken = "rt-1" }, "127.0.0.1");
            Assert.NotEqual("rt-1", rotated.RefreshToken);
            Assert.False(string.IsNullOrWhiteSpace(rotated.AccessToken));

            var grace = await service.RefreshTokenAsync(
                new RefreshTokenRequestDto { SessionId = "sess-1", RefreshToken = "rt-1" }, "127.0.0.1");
            Assert.Equal("rt-1", grace.RefreshToken);
            Assert.False(string.IsNullOrWhiteSpace(grace.AccessToken));

            var reuseEx = await Assert.ThrowsAsync<AuthFailureException>(() =>
                service.RefreshTokenAsync(new RefreshTokenRequestDto { SessionId = "sess-1", RefreshToken = "rt-1" }, "127.0.0.1"));
            Assert.Equal(401, reuseEx.StatusCode);
            auditMock.Verify(a => a.WriteAsync(
                It.Is<AuditLogWriteRequest>(x => x.Action == "REFRESH_TOKEN_REUSE"),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ForgotAndResetPassword_ConsumesOtpAndUpdatesPassword()
        {
            var repoMock = new Mock<IAuthRepository>();
            var auditMock = new Mock<IAuditService>();
            var now = new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);
            string? capturedOtpHash = null;

            repoMock.Setup(r => r.GetUserByLoginAsync("faculty.amit", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new AuthUserCredentialRecord
                {
                    UserId = 20,
                    Username = "faculty.amit",
                    Email = "amit@cms.edu.in",
                    FullName = "Prof. Amit Kulkarni",
                    IsActive = true
                });

            repoMock.Setup(r => r.CreatePasswordResetTokenAsync(20, It.IsAny<string>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .Callback<long, string, DateTime, CancellationToken>((_, otpHash, _, _) => capturedOtpHash = otpHash)
                .ReturnsAsync(1L);

            var service = CreateService(repoMock.Object, auditMock.Object, now, exposeDevOtp: true);

            var forgot = await service.ForgotPasswordAsync(
                new ForgotPasswordRequestDto { UsernameOrEmail = "faculty.amit" }, "127.0.0.1");

            Assert.False(string.IsNullOrWhiteSpace(forgot.DevOtpPreview));
            Assert.Equal(capturedOtpHash, _jwtService.HashToken(forgot.DevOtpPreview!));

            repoMock.Setup(r => r.ConsumePasswordResetTokenAsync(
                    20, capturedOtpHash!, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PasswordResetConsumeResultRecord { IsConsumed = true, TokenId = 1, Status = "PasswordResetSuccess" });

            await service.ResetPasswordAsync(
                new ResetPasswordRequestDto
                {
                    UsernameOrEmail = "faculty.amit",
                    OtpCode = forgot.DevOtpPreview!,
                    NewPassword = "NewStrong@2026",
                    ConfirmPassword = "NewStrong@2026"
                },
                "127.0.0.1");

            auditMock.Verify(a => a.WriteAsync(
                It.Is<AuditLogWriteRequest>(x => x.Action == "PASSWORD_RESET" && x.EntityId == "20"),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task GetMenuForUserAsync_BuildsOrderedNestedTree()
        {
            var repoMock = new Mock<IAuthRepository>();
            repoMock.Setup(r => r.GetMenuByUserAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new MenuItemDto { MenuItemId = 14, ParentMenuItemId = null, ModuleCode = "REPORTS", Title = "Reports", DisplayOrder = 14 },
                    new MenuItemDto { MenuItemId = 101, ParentMenuItemId = 14, ModuleCode = "AUDIT", Title = "Audit Log Viewer", DisplayOrder = 2 },
                    new MenuItemDto { MenuItemId = 100, ParentMenuItemId = 14, ModuleCode = "REPORTS", Title = "MIS Summary", DisplayOrder = 1 },
                    new MenuItemDto { MenuItemId = 1, ParentMenuItemId = null, ModuleCode = "AUTH", Title = "Auth & Users", DisplayOrder = 1 }
                });

            var service = CreateService(repoMock.Object);
            var tree = await service.GetMenuForUserAsync(1);

            Assert.Equal(2, tree.Count);
            Assert.Equal("Auth & Users", tree[0].Title);
            Assert.Equal("Reports", tree[1].Title);
            Assert.Equal(2, tree[1].Children.Count);
            Assert.Equal("MIS Summary", tree[1].Children[0].Title);
            Assert.Equal("Audit Log Viewer", tree[1].Children[1].Title);
        }

        private AuthService CreateService(
            IAuthRepository repository,
            IAuditService? auditService = null,
            DateTimeOffset? fixedNow = null,
            bool exposeDevOtp = false)
        {
            var timeProvider = new FixedTimeProvider(fixedNow ?? new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero));
            return new AuthService(
                repository,
                _hasher,
                _jwtService,
                Options.Create(new JwtOptions
                {
                    Issuer = "CMS.Api",
                    Audience = "CMS.Web",
                    SigningKey = JwtOptions.NonProdFallbackSigningKey,
                    AccessTokenMinutes = 20,
                    RefreshTokenDays = 7
                }),
                Options.Create(new AuthPolicyOptions
                {
                    ExposeDevOtpPreview = exposeDevOtp
                }),
                auditService,
                null,
                timeProvider);
        }

        private sealed class FixedTimeProvider : TimeProvider
        {
            private readonly DateTimeOffset _utcNow;

            public FixedTimeProvider(DateTimeOffset utcNow)
            {
                _utcNow = utcNow;
            }

            public override DateTimeOffset GetUtcNow() => _utcNow;
        }
    }
}
