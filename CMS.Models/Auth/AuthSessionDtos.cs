// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Authentication, refresh token rotation, and DB-driven sidebar menu DTOs shared between BFF and API.

using System;
using System.Collections.Generic;

namespace CMS.Models.Auth
{
    public class LoginRequestDto
    {
        public string UsernameOrEmail { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;

        public string? OtpCode { get; set; }

        public string? ChallengeId { get; set; }

        public string? DeviceInfo { get; set; }
    }

    public class RefreshTokenRequestDto
    {
        public string SessionId { get; set; } = string.Empty;

        public string RefreshToken { get; set; } = string.Empty;
    }

    public class AuthSessionResponseDto
    {
        public string SessionId { get; set; } = string.Empty;

        public string AccessToken { get; set; } = string.Empty;

        public string RefreshToken { get; set; } = string.Empty;

        public DateTimeOffset AccessTokenExpiresAtUtc { get; set; }

        public DateTimeOffset RefreshTokenExpiresAtUtc { get; set; }

        public long UserId { get; set; }

        public string Username { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public List<string> RoleCodes { get; set; } = new List<string>();

        public bool RequiresPasswordChange { get; set; }

        public bool RequiresTwoFactor { get; set; }

        public string? ChallengeId { get; set; }

        public string? DevOtpPreview { get; set; }
    }

    public class MenuItemDto
    {
        public int MenuItemId { get; set; }

        public int? ParentMenuItemId { get; set; }

        public string ModuleCode { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        public string? IconSvgKey { get; set; }

        public string? AreaName { get; set; }

        public string? ControllerName { get; set; }

        public string? ActionName { get; set; }

        public string? RouteUrl { get; set; }

        public int DisplayOrder { get; set; }

        public List<MenuItemDto> Children { get; set; } = new List<MenuItemDto>();
    }
}
