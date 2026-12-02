// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: Authentication, password lifecycle, RBAC user/role management, session, and login history DTOs.

using System;
using System.Collections.Generic;
using CMS.Models.Common;

namespace CMS.Models.Auth
{
    public class VerifyTwoFactorRequestDto
    {
        public string ChallengeId { get; set; } = string.Empty;

        public string OtpCode { get; set; } = string.Empty;

        public string? DeviceInfo { get; set; }
    }

    public class LogoutRequestDto
    {
        public string? SessionId { get; set; }
    }

    public class ForgotPasswordRequestDto
    {
        public string UsernameOrEmail { get; set; } = string.Empty;
    }

    public class ForgotPasswordResponseDto
    {
        public string Message { get; set; } = string.Empty;

        public DateTimeOffset? ExpiresAtUtc { get; set; }

        public string? DevOtpPreview { get; set; }
    }

    public class ResetPasswordRequestDto
    {
        public string UsernameOrEmail { get; set; } = string.Empty;

        public string OtpCode { get; set; } = string.Empty;

        public string NewPassword { get; set; } = string.Empty;

        public string? ConfirmPassword { get; set; }
    }

    public class ChangePasswordRequestDto
    {
        public string CurrentPassword { get; set; } = string.Empty;

        public string NewPassword { get; set; } = string.Empty;

        public string? ConfirmPassword { get; set; }
    }

    public class UserSearchRequestDto : PagedRequest
    {
        public string? RoleCode { get; set; }

        public bool? IsActive { get; set; }
    }

    public class UserSummaryDto
    {
        public long UserId { get; set; }

        public string Username { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public long? DepartmentId { get; set; }

        public long? StudentId { get; set; }

        public long? FacultyId { get; set; }

        public bool IsActive { get; set; }

        public bool MustChangePassword { get; set; }

        public bool IsTwoFactorEnabled { get; set; }

        public int FailedLoginCount { get; set; }

        public DateTimeOffset? LockoutEndUtc { get; set; }

        public DateTimeOffset? LastLoginAtUtc { get; set; }

        public DateTimeOffset PasswordUpdatedAtUtc { get; set; }

        public DateTimeOffset CreatedAtUtc { get; set; }

        public DateTimeOffset UpdatedAtUtc { get; set; }

        public List<string> RoleCodes { get; set; } = new List<string>();

        public List<string> PermissionCodes { get; set; } = new List<string>();
    }

    public class UpsertUserRequestDto
    {
        public long? UserId { get; set; }

        public string Username { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public string? InitialPassword { get; set; }

        public long? DepartmentId { get; set; }

        public long? StudentId { get; set; }

        public long? FacultyId { get; set; }

        public bool IsActive { get; set; } = true;

        public bool MustChangePassword { get; set; } = true;

        public bool IsTwoFactorEnabled { get; set; }

        public List<string> RoleCodes { get; set; } = new List<string>();
    }

    public class SetUserStatusRequestDto
    {
        public bool IsActive { get; set; }

        public bool UnlockAccount { get; set; }

        public string? Reason { get; set; }
    }

    public class AdminResetPasswordRequestDto
    {
        public string NewPassword { get; set; } = string.Empty;

        public bool MustChangePassword { get; set; } = true;

        public bool RevokeExistingSessions { get; set; } = true;
    }

    public class AdminResetPasswordResponseDto
    {
        public long UserId { get; set; }

        public bool MustChangePassword { get; set; }

        public int RevokedSessionCount { get; set; }
    }

    public class RoleSummaryDto
    {
        public int RoleId { get; set; }

        public string RoleCode { get; set; } = string.Empty;

        public string RoleName { get; set; } = string.Empty;

        public string? Description { get; set; }

        public bool RequiresTwoFactor { get; set; }

        public bool IsSystemRole { get; set; }

        public bool IsActive { get; set; }

        public List<PermissionSummaryDto> Permissions { get; set; } = new List<PermissionSummaryDto>();
    }

    public class PermissionSummaryDto
    {
        public int PermissionId { get; set; }

        public string PermissionCode { get; set; } = string.Empty;

        public string ModuleCode { get; set; } = string.Empty;

        public string? Description { get; set; }

        public bool IsActive { get; set; }
    }

    public class UserSessionDto
    {
        public string SessionId { get; set; } = string.Empty;

        public long UserId { get; set; }

        public DateTimeOffset AccessTokenExpiresAtUtc { get; set; }

        public DateTimeOffset RefreshTokenExpiresAtUtc { get; set; }

        public string? DeviceInfo { get; set; }

        public string? IpAddress { get; set; }

        public bool IsRevoked { get; set; }

        public DateTimeOffset? RevokedAtUtc { get; set; }

        public DateTimeOffset CreatedAtUtc { get; set; }

        public DateTimeOffset LastActivityAtUtc { get; set; }

        public bool IsCurrentSession { get; set; }
    }

    public class LoginHistoryDto
    {
        public long LoginHistoryId { get; set; }

        public long? UserId { get; set; }

        public string UsernameAttempted { get; set; } = string.Empty;

        public bool IsSuccess { get; set; }

        public string? FailureReason { get; set; }

        public string? IpAddress { get; set; }

        public string? UserAgent { get; set; }

        public DateTimeOffset OccurredAtUtc { get; set; }
    }
}
