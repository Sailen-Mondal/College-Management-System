// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: RFC 7519 HS256 JWT token issuer and SHA-256 refresh/OTP token cryptographic utility.

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace CMS.Business.Auth
{
    public sealed class JwtTokenService : IJwtTokenService
    {
        private readonly JwtOptions _options;

        public JwtTokenService(IOptions<JwtOptions> options)
        {
            ArgumentNullException.ThrowIfNull(options);
            _options = options.Value;
        }

        public IssuedAccessToken GenerateAccessToken(JwtTokenUserDescriptor user, DateTimeOffset? nowUtc = null)
        {
            ArgumentNullException.ThrowIfNull(user);

            if (string.IsNullOrWhiteSpace(_options.SigningKey) || _options.SigningKey.Length < 32)
            {
                throw new InvalidOperationException("Jwt:SigningKey must be at least 32 characters long.");
            }

            var utcNow = nowUtc ?? DateTimeOffset.UtcNow;
            var minutes = _options.AccessTokenMinutes > 0 ? _options.AccessTokenMinutes : 20;
            var expiresAtUtc = utcNow.AddMinutes(minutes);

            var headerJson = JsonSerializer.SerializeToUtf8Bytes(new Dictionary<string, object>
            {
                ["alg"] = "HS256",
                ["typ"] = "JWT"
            });

            var payload = new Dictionary<string, object>
            {
                ["iss"] = string.IsNullOrWhiteSpace(_options.Issuer) ? "CMS.Api" : _options.Issuer,
                ["aud"] = string.IsNullOrWhiteSpace(_options.Audience) ? "CMS.Web" : _options.Audience,
                ["sub"] = user.UserId.ToString(CultureInfo.InvariantCulture),
                ["unique_name"] = user.Username,
                ["name"] = user.FullName,
                ["email"] = user.Email,
                ["cms_sid"] = user.SessionId,
                ["jti"] = Guid.NewGuid().ToString("N"),
                ["iat"] = utcNow.ToUnixTimeSeconds(),
                ["nbf"] = utcNow.ToUnixTimeSeconds(),
                ["exp"] = expiresAtUtc.ToUnixTimeSeconds()
            };

            if (user.RoleCodes is { Count: > 0 })
            {
                payload["role"] = user.RoleCodes;
            }

            if (user.PermissionCodes is { Count: > 0 })
            {
                payload["cms_perm"] = user.PermissionCodes;
            }

            if (user.DepartmentId.HasValue)
            {
                payload["cms_dept_id"] = user.DepartmentId.Value.ToString(CultureInfo.InvariantCulture);
            }

            if (user.StudentId.HasValue)
            {
                payload["cms_student_id"] = user.StudentId.Value.ToString(CultureInfo.InvariantCulture);
            }

            if (user.FacultyId.HasValue)
            {
                payload["cms_faculty_id"] = user.FacultyId.Value.ToString(CultureInfo.InvariantCulture);
            }

            if (user.WardStudentIds is { Count: > 0 })
            {
                payload["cms_ward_id"] = user.WardStudentIds
                    .Select(w => w.ToString(CultureInfo.InvariantCulture))
                    .ToArray();
            }

            var payloadJson = JsonSerializer.SerializeToUtf8Bytes(payload);
            var unsignedToken = $"{Base64UrlEncode(headerJson)}.{Base64UrlEncode(payloadJson)}";

            var keyBytes = Encoding.UTF8.GetBytes(_options.SigningKey);
            using var hmac = new HMACSHA256(keyBytes);
            var signatureBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(unsignedToken));

            var token = $"{unsignedToken}.{Base64UrlEncode(signatureBytes)}";
            return new IssuedAccessToken(token, expiresAtUtc);
        }

        public string GenerateRefreshToken()
        {
            return Base64UrlEncode(RandomNumberGenerator.GetBytes(48));
        }

        public string GenerateOpaqueIdentifier()
        {
            return Guid.NewGuid().ToString("N");
        }

        public string GenerateNumericOtp(int digits = 6)
        {
            if (digits is < 4 or > 10)
            {
                throw new ArgumentOutOfRangeException(nameof(digits), "OTP digits must be between 4 and 10.");
            }

            var maxExclusive = 1;
            for (var i = 0; i < digits; i++)
            {
                maxExclusive *= 10;
            }

            var code = RandomNumberGenerator.GetInt32(0, maxExclusive);
            return code.ToString($"D{digits}", CultureInfo.InvariantCulture);
        }

        public string HashToken(string rawToken)
        {
            if (string.IsNullOrEmpty(rawToken))
            {
                throw new ArgumentException("Token value cannot be null or empty.", nameof(rawToken));
            }

            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
            return Convert.ToHexString(bytes);
        }

        private static string Base64UrlEncode(byte[] bytes)
        {
            return Convert.ToBase64String(bytes)
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');
        }
    }
}
