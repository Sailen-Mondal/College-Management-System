// Author: Anushka
// Date: 2026-12-03
// Purpose: FluentValidation rules for Module 04 Student Information System API payloads.

using CMS.Models.Students;
using FluentValidation;

namespace CMS.Api.Controllers.Students
{
    public sealed class UpsertStudentValidator : AbstractValidator<UpsertStudentRequest>
    {
        public UpsertStudentValidator()
        {
            RuleFor(x => x.EnrolmentNo).NotEmpty().MaximumLength(32);
            RuleFor(x => x.AcademicYearId).GreaterThan(0);
            RuleFor(x => x.ProgramId).GreaterThan(0);
            RuleFor(x => x.CurrentSemester).InclusiveBetween(1, 12);
            RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
            RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
            RuleFor(x => x.Mobile).NotEmpty().MaximumLength(20);
        }
    }

    public sealed class BulkPromoteValidator : AbstractValidator<BulkPromoteStudentsRequest>
    {
        public BulkPromoteValidator()
        {
            RuleFor(x => x.AcademicYearId).GreaterThan(0);
            RuleFor(x => x.ProgramId).GreaterThan(0);
            RuleFor(x => x.FromSemester).InclusiveBetween(1, 12);
            RuleFor(x => x.ToSemester).InclusiveBetween(1, 12);
            RuleFor(x => x.Decision).NotEmpty().Must(d => StudentConstants.PromotionDecisions.Contains(d, StringComparer.OrdinalIgnoreCase));
        }
    }

    public sealed class IssueCertificateValidator : AbstractValidator<IssueCertificateRequest>
    {
        public IssueCertificateValidator()
        {
            RuleFor(x => x.StudentId).GreaterThan(0);
            RuleFor(x => x.CertificateType).NotEmpty().Must(t => StudentConstants.CertificateTypes.Contains(t, StringComparer.OrdinalIgnoreCase));
        }
    }
}
