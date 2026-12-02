// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: ViewModels for authentication, 2FA OTP, password lifecycle, and user/role/session management hub.

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using CMS.Models.Auth;
using CMS.Models.Common;

namespace CMS.Web.Areas.Auth.Models
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Username or email is required.")]
        [StringLength(150)]
        [Display(Name = "Username or Email")]
        public string UsernameOrEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [DataType(DataType.Password)]
        [StringLength(256)]
        [Display(Name = "Password")]
        public string Password { get; set; } = string.Empty;

        public string ReturnUrl { get; set; } = string.Empty;

        public string InfoMessage { get; set; } = string.Empty;

        public string ErrorMessage { get; set; } = string.Empty;
    }

    public class VerifyOtpViewModel
    {
        [Required(ErrorMessage = "Two-factor challenge session has expired. Please sign in again.")]
        [StringLength(64)]
        public string ChallengeId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter the verification OTP code.")]
        [StringLength(16, MinimumLength = 4, ErrorMessage = "OTP code must be between 4 and 16 characters.")]
        [Display(Name = "One-Time Password (OTP)")]
        public string OtpCode { get; set; } = string.Empty;

        public string Username { get; set; } = string.Empty;

        public string ReturnUrl { get; set; } = string.Empty;

        public string DevOtpPreview { get; set; } = string.Empty;

        public string ErrorMessage { get; set; } = string.Empty;
    }

    public class ForgotPasswordViewModel
    {
        [Required(ErrorMessage = "Username or email is required.")]
        [StringLength(150)]
        [Display(Name = "Username or Registered Email")]
        public string UsernameOrEmail { get; set; } = string.Empty;

        public string StatusMessage { get; set; } = string.Empty;

        public string ErrorMessage { get; set; } = string.Empty;

        public string DevOtpPreview { get; set; } = string.Empty;

        public DateTimeOffset? ExpiresAtUtc { get; set; }
    }

    public class ResetPasswordViewModel
    {
        [Required(ErrorMessage = "Username or email is required.")]
        [StringLength(150)]
        [Display(Name = "Username or Email")]
        public string UsernameOrEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "Reset OTP code is required.")]
        [StringLength(16, MinimumLength = 4, ErrorMessage = "OTP code must be between 4 and 16 characters.")]
        [Display(Name = "Reset OTP Code")]
        public string OtpCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "New password is required.")]
        [StringLength(256, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters long.")]
        [DataType(DataType.Password)]
        [Display(Name = "New Password")]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please confirm your new password.")]
        [DataType(DataType.Password)]
        [Compare("NewPassword", ErrorMessage = "Confirm password does not match new password.")]
        [Display(Name = "Confirm New Password")]
        public string ConfirmPassword { get; set; } = string.Empty;

        public string DevOtpPreview { get; set; } = string.Empty;

        public string StatusMessage { get; set; } = string.Empty;

        public string ErrorMessage { get; set; } = string.Empty;
    }

    public class ChangePasswordViewModel
    {
        [Required(ErrorMessage = "Current password is required.")]
        [DataType(DataType.Password)]
        [StringLength(256)]
        [Display(Name = "Current Password")]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "New password is required.")]
        [StringLength(256, MinimumLength = 8, ErrorMessage = "New password must be at least 8 characters long.")]
        [DataType(DataType.Password)]
        [Display(Name = "New Password")]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please confirm your new password.")]
        [DataType(DataType.Password)]
        [Compare("NewPassword", ErrorMessage = "Confirm password does not match new password.")]
        [Display(Name = "Confirm New Password")]
        public string ConfirmPassword { get; set; } = string.Empty;

        public bool IsForcedChange { get; set; }

        public string ReturnUrl { get; set; } = string.Empty;

        public string StatusMessage { get; set; } = string.Empty;

        public string ErrorMessage { get; set; } = string.Empty;
    }

    public class UpsertUserFormModel
    {
        public long? UserId { get; set; }

        [Required(ErrorMessage = "Username is required.")]
        [StringLength(100)]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [StringLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(150)]
        public string FullName { get; set; } = string.Empty;

        [StringLength(256)]
        public string InitialPassword { get; set; } = string.Empty;

        public long? DepartmentId { get; set; }

        public long? StudentId { get; set; }

        public long? FacultyId { get; set; }

        public bool IsActive { get; set; } = true;

        public bool MustChangePassword { get; set; } = true;

        public bool IsTwoFactorEnabled { get; set; }

        public List<string> RoleCodes { get; set; } = new List<string>();
    }

    public class AuthAdminHubViewModel
    {
        public string ActiveTab { get; set; } = "users";

        public string SearchTerm { get; set; } = string.Empty;

        public string RoleCode { get; set; } = string.Empty;

        public bool? IsActiveFilter { get; set; }

        public int PageNumber { get; set; } = 1;

        public int HistoryPageNumber { get; set; } = 1;

        public bool ApiConnected { get; set; }

        public bool CurrentUserIsSuperAdmin { get; set; }

        public string StatusMessage { get; set; } = string.Empty;

        public string ErrorMessage { get; set; } = string.Empty;

        public PagedResult<UserSummaryDto> Users { get; set; } = new PagedResult<UserSummaryDto>();

        public List<RoleSummaryDto> Roles { get; set; } = new List<RoleSummaryDto>();

        public List<UserSessionDto> Sessions { get; set; } = new List<UserSessionDto>();

        public PagedResult<LoginHistoryDto> LoginHistory { get; set; } = new PagedResult<LoginHistoryDto>();

        public UpsertUserFormModel UserForm { get; set; } = new UpsertUserFormModel();
    }
}
