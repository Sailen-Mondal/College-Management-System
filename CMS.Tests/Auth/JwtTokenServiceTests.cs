// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: Unit tests for RFC 7519 HS256 JWT generation, token validation compatibility, and SHA-256 hashing.

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CMS.Business.Auth;
using CMS.Models.Common;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace CMS.Tests.Auth
{
    public sealed class JwtTokenServiceTests
    {
        [Fact]
        public void GenerateAccessToken_ValidatesWithJwtSecurityTokenHandlerAndIncludesClaims()
        {
            const string signingKey = "CMS_Test_JWT_Signing_Key_Min_32_Characters_Long";
            var service = new JwtTokenService(Options.Create(new JwtOptions
            {
                Issuer = "CMS.Api",
                Audience = "CMS.Web",
                SigningKey = signingKey,
                AccessTokenMinutes = 20
            }));

            var now = new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);
            var issued = service.GenerateAccessToken(
                new JwtTokenUserDescriptor
                {
                    UserId = 42,
                    Username = "faculty.amit",
                    Email = "amit@cms.edu.in",
                    FullName = "Prof. Amit Kulkarni",
                    SessionId = "sid-test-001",
                    DepartmentId = 3,
                    FacultyId = 19,
                    WardStudentIds = new[] { 101L, 102L },
                    RoleCodes = new[] { SecurityConstants.FACULTY, SecurityConstants.HOD },
                    PermissionCodes = new[] { "ATT_MARK", "EXM_MARKS_ENTER" }
                },
                now);

            Assert.Equal(now.AddMinutes(20), issued.ExpiresAtUtc);

            var handler = new JwtSecurityTokenHandler();
            var principal = handler.ValidateToken(
                issued.Token,
                new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = false,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = "CMS.Api",
                    ValidAudience = "CMS.Web",
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey))
                },
                out _);

            Assert.Equal("42", principal.FindFirstValue(ClaimTypes.NameIdentifier));
            Assert.Equal("faculty.amit", principal.FindFirstValue(ClaimTypes.Name) ?? principal.FindFirstValue("unique_name"));
            Assert.Equal("sid-test-001", principal.FindFirstValue(SecurityConstants.OwinSessionIdClaim));
            Assert.Equal("3", principal.FindFirstValue("cms_dept_id"));
            Assert.Equal("19", principal.FindFirstValue("cms_faculty_id"));
            Assert.True(principal.IsInRole(SecurityConstants.FACULTY));
            Assert.True(principal.IsInRole(SecurityConstants.HOD));
            Assert.Contains(principal.FindAll("cms_perm"), c => c.Value == "ATT_MARK");
        }

        [Fact]
        public void HashTokenAndGenerateOtp_ProduceDeterministicSha256HexAndSixDigitOtp()
        {
            var service = new JwtTokenService(Options.Create(new JwtOptions
            {
                SigningKey = JwtOptions.NonProdFallbackSigningKey
            }));

            var hash1 = service.HashToken("sample-refresh-token");
            var hash2 = service.HashToken("sample-refresh-token");

            Assert.Equal(64, hash1.Length);
            Assert.Equal(hash1, hash2);

            var otp = service.GenerateNumericOtp(6);
            Assert.Equal(6, otp.Length);
            Assert.All(otp, ch => Assert.True(char.IsDigit(ch)));
        }
    }
}
