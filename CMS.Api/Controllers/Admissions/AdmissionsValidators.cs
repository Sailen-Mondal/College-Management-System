// Author: Anushka
// Date: 2026-12-03
// Purpose: FluentValidation rules for Module 03 Admissions API payloads.

using CMS.Business.Admissions;
using CMS.Models.Admissions;
using FluentValidation;

namespace CMS.Api.Controllers.Admissions
{
    public sealed class UpsertAdmissionCycleValidator : AbstractValidator<UpsertAdmissionCycleRequest>
    {
        public UpsertAdmissionCycleValidator()
        {
            RuleFor(x => x.AcademicYearId).GreaterThan(0);
            RuleFor(x => x.ProgramId).GreaterThan(0);
            RuleFor(x => x.CycleCode).NotEmpty().MaximumLength(32);
            RuleFor(x => x.Title).NotEmpty().MaximumLength(150);
            RuleFor(x => x.TotalIntake).GreaterThan(0);
        }
    }

    public sealed class SubmitApplicationValidator : AbstractValidator<SubmitApplicationRequest>
    {
        public SubmitApplicationValidator()
        {
            RuleFor(x => x.CycleId)
                .GreaterThan(0)
                .WithMessage("Please select a valid admission cycle.");

            RuleFor(x => x.FullName)
                .NotEmpty().WithMessage("Full name is required.")
                .Must(name => !string.IsNullOrWhiteSpace(name) && name.Trim().Length >= 2)
                .WithMessage("Full name must be at least 2 characters.")
                .MaximumLength(150).WithMessage("Full name must not exceed 150 characters.");

            RuleFor(x => x.DateOfBirth)
                .Must(AdmissionsValidationRules.IsValidDateOfBirth)
                .WithMessage("Date of birth must be between 01-Jan-1940 and at least 14 years ago.");

            RuleFor(x => x.Category)
                .NotEmpty().WithMessage("Admission category is required.")
                .Must(c => !string.IsNullOrWhiteSpace(c) && AdmissionsConstants.Categories.Contains(c.Trim(), StringComparer.OrdinalIgnoreCase))
                .WithMessage("Please select a valid admission category.");

            RuleFor(x => x.City)
                .MaximumLength(80)
                .When(x => !string.IsNullOrWhiteSpace(x.City))
                .WithMessage("City must not exceed 80 characters.");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Email address is required.")
                .MaximumLength(256).WithMessage("Email address must not exceed 256 characters.")
                .Must(AdmissionsValidationRules.IsValidEmail)
                .WithMessage("Please enter a valid email address (e.g. applicant@example.com).");

            RuleFor(x => x.Mobile)
                .NotEmpty().WithMessage("Mobile number is required.")
                .MaximumLength(20).WithMessage("Mobile number must not exceed 20 characters.")
                .Must(AdmissionsValidationRules.IsValidMobile)
                .WithMessage("Please enter a valid 10-digit Indian mobile number (e.g. +919830011223).");

            RuleFor(x => x.GuardianName)
                .MaximumLength(150)
                .When(x => !string.IsNullOrWhiteSpace(x.GuardianName));

            RuleFor(x => x.GuardianMobile)
                .MaximumLength(20)
                .Must(AdmissionsValidationRules.IsValidMobile)
                .When(x => !string.IsNullOrWhiteSpace(x.GuardianMobile))
                .WithMessage("Please enter a valid 10-digit guardian mobile number.");

            RuleFor(x => x.AddressLine)
                .MaximumLength(250)
                .When(x => !string.IsNullOrWhiteSpace(x.AddressLine));

            RuleFor(x => x.State)
                .MaximumLength(80)
                .When(x => !string.IsNullOrWhiteSpace(x.State));

            RuleFor(x => x.TwelfthPercent)
                .InclusiveBetween(0m, 100m)
                .WithMessage("12th score percentage must be between 0 and 100.");

            RuleFor(x => x.EntranceScore)
                .InclusiveBetween(0m, 9999.99m)
                .WithMessage("Entrance score must be between 0 and 9999.99.");
        }
    }
}
