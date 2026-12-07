// Author: Anushka
// Date: 2026-12-03
// Purpose: FluentValidation rules for Module 03 Admissions API payloads.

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
            RuleFor(x => x.CycleId).GreaterThan(0);
            RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
            RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
            RuleFor(x => x.Mobile).NotEmpty().MaximumLength(20);
            RuleFor(x => x.TwelfthPercent).InclusiveBetween(0m, 100m);
            RuleFor(x => x.EntranceScore).GreaterThanOrEqualTo(0m);
        }
    }
}
