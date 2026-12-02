// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: FluentValidation request validators for AuthController and UsersController endpoints.

using CMS.Models.Auth;
using CMS.Models.Common;
using FluentValidation;

namespace CMS.Api.Controllers.Auth
{
    public sealed class LoginRequestValidator : AbstractValidator<LoginRequestDto>
    {
        public LoginRequestValidator()
        {
            RuleFor(x => x.UsernameOrEmail).NotEmpty().MaximumLength(150);
            RuleFor(x => x.Password).NotEmpty().MaximumLength(256);
            RuleFor(x => x.OtpCode).MaximumLength(16);
            RuleFor(x => x.ChallengeId).MaximumLength(64);
            RuleFor(x => x.DeviceInfo).MaximumLength(256);
        }
    }

    public sealed class VerifyTwoFactorRequestValidator : AbstractValidator<VerifyTwoFactorRequestDto>
    {
        public VerifyTwoFactorRequestValidator()
        {
            RuleFor(x => x.ChallengeId).NotEmpty().MaximumLength(64);
            RuleFor(x => x.OtpCode).NotEmpty().Length(4, 16);
            RuleFor(x => x.DeviceInfo).MaximumLength(256);
        }
    }

    public sealed class RefreshTokenRequestValidator : AbstractValidator<RefreshTokenRequestDto>
    {
        public RefreshTokenRequestValidator()
        {
            RuleFor(x => x.SessionId).NotEmpty().MaximumLength(64);
            RuleFor(x => x.RefreshToken).NotEmpty().MaximumLength(512);
        }
    }

    public sealed class ForgotPasswordRequestValidator : AbstractValidator<ForgotPasswordRequestDto>
    {
        public ForgotPasswordRequestValidator()
        {
            RuleFor(x => x.UsernameOrEmail).NotEmpty().MaximumLength(150);
        }
    }

    public sealed class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequestDto>
    {
        public ResetPasswordRequestValidator()
        {
            RuleFor(x => x.UsernameOrEmail).NotEmpty().MaximumLength(150);
            RuleFor(x => x.OtpCode).NotEmpty().Length(4, 16);
            RuleFor(x => x.NewPassword).NotEmpty().MinimumLength(8).MaximumLength(256);
            RuleFor(x => x.ConfirmPassword)
                .Equal(x => x.NewPassword)
                .When(x => !string.IsNullOrEmpty(x.ConfirmPassword))
                .WithMessage("ConfirmPassword must match NewPassword.");
        }
    }

    public sealed class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequestDto>
    {
        public ChangePasswordRequestValidator()
        {
            RuleFor(x => x.CurrentPassword).NotEmpty().MaximumLength(256);
            RuleFor(x => x.NewPassword).NotEmpty().MinimumLength(8).MaximumLength(256);
            RuleFor(x => x.ConfirmPassword)
                .Equal(x => x.NewPassword)
                .When(x => !string.IsNullOrEmpty(x.ConfirmPassword))
                .WithMessage("ConfirmPassword must match NewPassword.");
        }
    }

    public sealed class UpsertUserRequestValidator : AbstractValidator<UpsertUserRequestDto>
    {
        public UpsertUserRequestValidator()
        {
            RuleFor(x => x.Username).NotEmpty().MaximumLength(100);
            RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(150);
            RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
            RuleFor(x => x.InitialPassword)
                .NotEmpty()
                .MinimumLength(8)
                .MaximumLength(256)
                .When(x => !x.UserId.HasValue || x.UserId.Value <= 0)
                .WithMessage("InitialPassword is required when creating a new user.");
            RuleFor(x => x.InitialPassword)
                .MinimumLength(8)
                .MaximumLength(256)
                .When(x => !string.IsNullOrWhiteSpace(x.InitialPassword));
            RuleFor(x => x.RoleCodes)
                .NotEmpty()
                .WithMessage("At least one RBAC role code must be assigned.");
            RuleForEach(x => x.RoleCodes)
                .Must(code => SecurityConstants.Roles.All.Contains(code?.Trim(), StringComparer.OrdinalIgnoreCase))
                .WithMessage("One or more role codes are invalid.");
        }
    }

    public sealed class SetUserStatusRequestValidator : AbstractValidator<SetUserStatusRequestDto>
    {
        public SetUserStatusRequestValidator()
        {
            RuleFor(x => x.Reason).MaximumLength(250);
        }
    }

    public sealed class AdminResetPasswordRequestValidator : AbstractValidator<AdminResetPasswordRequestDto>
    {
        public AdminResetPasswordRequestValidator()
        {
            RuleFor(x => x.NewPassword).NotEmpty().MinimumLength(8).MaximumLength(256);
        }
    }
}
