// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: Strongly-typed JWT and authentication security policy configuration options.

using CMS.Models.Common;

namespace CMS.Business.Auth
{
    public sealed class JwtOptions
    {
        public const string SectionName = "Jwt";
        public const string NonProdFallbackSigningKey = "CMS_Phase0_NonProd_Development_Signing_Key_Min_32_Bytes";

        public string Issuer { get; set; } = "CMS.Api";

        public string Audience { get; set; } = "CMS.Web";

        public string SigningKey { get; set; } = string.Empty;

        public int AccessTokenMinutes { get; set; } = 20;

        public int RefreshTokenDays { get; set; } = 7;
    }

    public sealed class AuthPolicyOptions
    {
        public const string SectionName = "Auth";

        public int MaxFailedAttempts { get; set; } = 5;

        public int LockoutMinutes { get; set; } = 15;

        public int RefreshGraceSeconds { get; set; } = 15;

        public int PasswordResetOtpMinutes { get; set; } = 15;

        public int TwoFactorOtpMinutes { get; set; } = 5;

        public int TwoFactorMaxAttempts { get; set; } = 5;

        public int MinPasswordLength { get; set; } = 8;

        public bool RequireUppercase { get; set; } = true;

        public bool RequireLowercase { get; set; } = true;

        public bool RequireDigit { get; set; } = true;

        public bool RequireSpecialChar { get; set; } = true;

        public bool ExposeDevOtpPreview { get; set; }

        public string[] TwoFactorRequiredRoles { get; set; } =
        {
            SecurityConstants.SUPER_ADMIN,
            SecurityConstants.ACCOUNTANT,
            SecurityConstants.EXAM_CONTROLLER
        };
    }
}
