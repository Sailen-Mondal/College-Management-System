// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: JWT access token issuance, cryptographic refresh token generation, and SHA-256 token hashing contract.

namespace CMS.Business.Auth
{
    public sealed class JwtTokenUserDescriptor
    {
        public long UserId { get; set; }

        public string Username { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public string SessionId { get; set; } = string.Empty;

        public long? DepartmentId { get; set; }

        public long? StudentId { get; set; }

        public long? FacultyId { get; set; }

        public IReadOnlyList<long> WardStudentIds { get; set; } = Array.Empty<long>();

        public IReadOnlyList<string> RoleCodes { get; set; } = Array.Empty<string>();

        public IReadOnlyList<string> PermissionCodes { get; set; } = Array.Empty<string>();
    }

    public sealed record IssuedAccessToken(string Token, DateTimeOffset ExpiresAtUtc);

    public interface IJwtTokenService
    {
        IssuedAccessToken GenerateAccessToken(JwtTokenUserDescriptor user, DateTimeOffset? nowUtc = null);

        string GenerateRefreshToken();

        string GenerateOpaqueIdentifier();

        string GenerateNumericOtp(int digits = 6);

        string HashToken(string rawToken);
    }
}
