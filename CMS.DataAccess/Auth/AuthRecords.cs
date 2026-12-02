// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: Data-access records representing auth SP rows for credentials, sessions, OTP challenges, and login history.

using System;
using System.Collections.Generic;

namespace CMS.DataAccess.Auth
{
    public sealed class AuthUserCredentialRecord
    {
        public long UserId { get; set; }

        public string Username { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public string PasswordHash { get; set; } = string.Empty;

        public string PasswordSalt { get; set; } = string.Empty;

        public long? DepartmentId { get; set; }

        public long? StudentId { get; set; }

        public long? FacultyId { get; set; }

        public bool IsActive { get; set; }

        public bool MustChangePassword { get; set; }

        public bool IsTwoFactorEnabled { get; set; }

        public bool RequiresTwoFactorByRole { get; set; }

        public int FailedLoginCount { get; set; }

        public DateTimeOffset? LockoutEndUtc { get; set; }

        public DateTimeOffset? LastLoginAtUtc { get; set; }

        public DateTimeOffset PasswordUpdatedAtUtc { get; set; }

        public DateTimeOffset CreatedAtUtc { get; set; }

        public DateTimeOffset UpdatedAtUtc { get; set; }

        public IReadOnlyList<string> RoleCodes { get; set; } = Array.Empty<string>();

        public IReadOnlyList<string> PermissionCodes { get; set; } = Array.Empty<string>();

        public IReadOnlyList<long> WardStudentIds { get; set; } = Array.Empty<long>();
    }

    public sealed class LoginOutcomeRecord
    {
        public int FailedLoginCount { get; set; }

        public DateTimeOffset? LockoutEndUtc { get; set; }

        public long LoginHistoryId { get; set; }
    }

    public sealed class AuthSessionRecord
    {
        public string SessionId { get; set; } = string.Empty;

        public long UserId { get; set; }

        public string RefreshTokenHash { get; set; } = string.Empty;

        public string? PreviousRefreshTokenHash { get; set; }

        public DateTimeOffset? PreviousTokenGraceUntilUtc { get; set; }

        public DateTimeOffset AccessTokenExpiresAtUtc { get; set; }

        public DateTimeOffset RefreshTokenExpiresAtUtc { get; set; }

        public string? DeviceInfo { get; set; }

        public string? IpAddress { get; set; }

        public bool IsRevoked { get; set; }

        public DateTimeOffset? RevokedAtUtc { get; set; }

        public DateTimeOffset CreatedAtUtc { get; set; }

        public DateTimeOffset LastActivityAtUtc { get; set; }
    }

    public sealed class SessionRotateResultRecord
    {
        public string RotationStatus { get; set; } = string.Empty;

        public string SessionId { get; set; } = string.Empty;

        public long UserId { get; set; }

        public DateTimeOffset? AccessTokenExpiresAtUtc { get; set; }

        public DateTimeOffset? RefreshTokenExpiresAtUtc { get; set; }

        public DateTimeOffset? PreviousTokenGraceUntilUtc { get; set; }
    }

    public sealed class TwoFactorVerifyResultRecord
    {
        public bool IsVerified { get; set; }

        public string VerificationStatus { get; set; } = string.Empty;

        public string ChallengeId { get; set; } = string.Empty;

        public long UserId { get; set; }

        public string? Purpose { get; set; }

        public int AttemptCount { get; set; }
    }

    public sealed class PasswordResetConsumeResultRecord
    {
        public bool IsConsumed { get; set; }

        public long TokenId { get; set; }

        public string Status { get; set; } = string.Empty;
    }
}
