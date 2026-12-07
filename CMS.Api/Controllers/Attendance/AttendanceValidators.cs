// Author: Anushka
// Date: 2026-12-03
// Purpose: FluentValidation rules for Attendance API payloads (FR-ATT-01..06).

using CMS.Models.Attendance;
using FluentValidation;

namespace CMS.Api.Controllers.Attendance
{
    public sealed class CapturePeriodAttendanceValidator : AbstractValidator<CapturePeriodAttendanceRequest>
    {
        public CapturePeriodAttendanceValidator()
        {
            RuleFor(x => x.TimetableEntryId).GreaterThan(0);
            RuleFor(x => x.Markings).NotEmpty();
            RuleForEach(x => x.Markings).ChildRules(m =>
            {
                m.RuleFor(i => i.StudentId).GreaterThan(0);
                m.RuleFor(i => i.EnrolmentNo).NotEmpty().MaximumLength(32);
                m.RuleFor(i => i.StudentName).NotEmpty().MaximumLength(150);
                m.RuleFor(i => i.Status)
                    .NotEmpty()
                    .Must(s => AttendanceConstants.ValidStatuses.Contains(s.Trim().ToUpperInvariant(), StringComparer.Ordinal))
                    .WithMessage("Status must be P, A, L, or O.");
            });
        }
    }

    public sealed class CreateCondonationValidator : AbstractValidator<CreateCondonationRequest>
    {
        public CreateCondonationValidator()
        {
            RuleFor(x => x.AcademicYearId).GreaterThan(0);
            RuleFor(x => x.SemesterNumber).InclusiveBetween(1, 12);
            RuleFor(x => x.StudentId).GreaterThan(0);
            RuleFor(x => x.EnrolmentNo).NotEmpty().MaximumLength(32);
            RuleFor(x => x.StudentName).NotEmpty().MaximumLength(150);
            RuleFor(x => x.CurrentPercent).InclusiveBetween(0m, 100m);
            RuleFor(x => x.Reason).NotEmpty().MaximumLength(400);
        }
    }

    public sealed class ReviewCondonationValidator : AbstractValidator<ReviewCondonationRequest>
    {
        public ReviewCondonationValidator()
        {
            RuleFor(x => x.Status)
                .NotEmpty()
                .Must(s => s.Equals("Approved", StringComparison.OrdinalIgnoreCase) || s.Equals("Rejected", StringComparison.OrdinalIgnoreCase));
            RuleFor(x => x.ReviewerRemarks).MaximumLength(300);
        }
    }

    public sealed class BiometricBatchImportValidator : AbstractValidator<BiometricBatchImportRequest>
    {
        public BiometricBatchImportValidator()
        {
            RuleFor(x => x.Punches).NotEmpty();
            RuleForEach(x => x.Punches).ChildRules(p =>
            {
                p.RuleFor(i => i.EmployeeCode).NotEmpty().MaximumLength(32);
                p.RuleFor(i => i.DeviceId).NotEmpty().MaximumLength(64);
                p.RuleFor(i => i.Direction)
                    .NotEmpty()
                    .Must(d => AttendanceConstants.BiometricDirections.Contains(d.Trim().ToUpperInvariant(), StringComparer.Ordinal));
            });
        }
    }
}
