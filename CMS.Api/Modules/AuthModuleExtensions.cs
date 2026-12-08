// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: DI registration and authorization policy configuration for Auth, RBAC & Users (PRD Section 7.1).

using CMS.Api.Controllers.Auth;
using CMS.Business.Auth;
using CMS.DataAccess.Auth;
using CMS.Models.Auth;
using CMS.Models.Common;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;

namespace CMS.Api.Modules
{
    public static class AuthModuleExtensions
    {
        public static IServiceCollection AddAuthModule(
            this IServiceCollection services,
            IConfiguration? configuration = null)
        {
            ArgumentNullException.ThrowIfNull(services);

            services.AddOptions<JwtOptions>()
                .Configure<IHostEnvironment>((options, env) =>
                {
                    configuration?.GetSection(JwtOptions.SectionName).Bind(options);

                    var hasConfiguredKey = !string.IsNullOrWhiteSpace(options.SigningKey)
                        && !options.SigningKey.StartsWith("REPLACE_", StringComparison.OrdinalIgnoreCase);

                    if (!hasConfiguredKey && !env.IsProduction())
                    {
                        options.SigningKey = JwtOptions.NonProdFallbackSigningKey;
                    }
                });

            services.AddOptions<AuthPolicyOptions>()
                .Configure<IHostEnvironment>((options, env) =>
                {
                    configuration?.GetSection(AuthPolicyOptions.SectionName).Bind(options);

                    if (env.IsProduction())
                    {
                        options.ExposeDevOtpPreview = false;
                    }
                    else
                    {
                        var configuredPreview = configuration?[$"{AuthPolicyOptions.SectionName}:ExposeDevOtpPreview"];
                        if (string.IsNullOrWhiteSpace(configuredPreview))
                        {
                            options.ExposeDevOtpPreview = true;
                        }
                    }
                });

            services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
            services.AddSingleton<IJwtTokenService, JwtTokenService>();
            services.AddScoped<IAuthRepository, SqlAuthRepository>();
            services.AddScoped<IAuthService, AuthService>();

            services.AddScoped<IValidator<LoginRequestDto>, LoginRequestValidator>();
            services.AddScoped<IValidator<VerifyTwoFactorRequestDto>, VerifyTwoFactorRequestValidator>();
            services.AddScoped<IValidator<RefreshTokenRequestDto>, RefreshTokenRequestValidator>();
            services.AddScoped<IValidator<ForgotPasswordRequestDto>, ForgotPasswordRequestValidator>();
            services.AddScoped<IValidator<ResetPasswordRequestDto>, ResetPasswordRequestValidator>();
            services.AddScoped<IValidator<ChangePasswordRequestDto>, ChangePasswordRequestValidator>();
            services.AddScoped<IValidator<UpsertUserRequestDto>, UpsertUserRequestValidator>();
            services.AddScoped<IValidator<SetUserStatusRequestDto>, SetUserStatusRequestValidator>();
            services.AddScoped<IValidator<AdminResetPasswordRequestDto>, AdminResetPasswordRequestValidator>();

            services.PostConfigure<AuthorizationOptions>(options =>
            {
                options.AddPolicy("RequireSuperAdmin", policy =>
                    policy.RequireRole(SecurityConstants.SUPER_ADMIN));

                options.AddPolicy("RequireAuditViewer", policy =>
                    policy.RequireAssertion(ctx =>
                        ctx.User.IsInRole(SecurityConstants.SUPER_ADMIN)
                        || ctx.User.IsInRole(SecurityConstants.PRINCIPAL)
                        || ctx.User.IsInRole(SecurityConstants.REGISTRAR)
                        || ctx.User.HasClaim("cms_perm", "RPT.AUDIT.VIEW")));

                options.AddPolicy("RequireUserViewer", policy =>
                    policy.RequireAssertion(ctx =>
                        ctx.User.IsInRole(SecurityConstants.SUPER_ADMIN)
                        || ctx.User.IsInRole(SecurityConstants.PRINCIPAL)
                        || ctx.User.IsInRole(SecurityConstants.REGISTRAR)
                        || ctx.User.HasClaim("cms_perm", "AUTH.USERS.VIEW")
                        || ctx.User.HasClaim("cms_perm", "AUTH.USERS.MANAGE")));

                options.AddPolicy("RequireUserManager", policy =>
                    policy.RequireAssertion(ctx =>
                        ctx.User.IsInRole(SecurityConstants.SUPER_ADMIN)
                        || ctx.User.IsInRole(SecurityConstants.REGISTRAR)
                        || ctx.User.HasClaim("cms_perm", "AUTH.USERS.MANAGE")));
            });

            return services;
        }
    }
}
