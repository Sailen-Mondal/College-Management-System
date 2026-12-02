// Author: Anushka
// Date: 2026-12-02
// Purpose: FluentValidation validators for Module 05 Faculty & Staff API request payloads (FR-FAC-01..06).

using CMS.Models.Faculty;
using FluentValidation;

namespace CMS.Api.Controllers.Faculty
{
    public sealed class UpsertFacultyProfileValidator : AbstractValidator<UpsertFacultyProfileRequest>
    {
        public UpsertFacultyProfileValidator()
        {
            RuleFor(x => x.DepartmentId).GreaterThan(0);
            RuleFor(x => x.EmployeeCode).NotEmpty().MaximumLength(32);
            RuleFor(x => x.FirstName).NotEmpty().MaximumLength(80);
            RuleFor(x => x.LastName).MaximumLength(80);
            RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
            RuleFor(x => x.Phone).MaximumLength(24);
            RuleFor(x => x.Designation).NotEmpty().MaximumLength(80);
            RuleFor(x => x.Qualification).NotEmpty().MaximumLength(200);
            RuleFor(x => x.Specialization).MaximumLength(200);
            RuleFor(x => x.OfficeRoom).MaximumLength(64);
            RuleFor(x => x.ExperienceYears).InclusiveBetween(0m, 70m);
            RuleFor(x => x.MaxWeeklyHours).InclusiveBetween(0, 60);
            RuleFor(x => x.EmploymentType)
                .NotEmpty()
                .Must(t => FacultyEntityConstants.EmploymentTypes.Contains(t, StringComparer.OrdinalIgnoreCase))
                .WithMessage("EmploymentType must be Permanent, Contract, Visiting, or Guest.");
            RuleFor(x => x.EmploymentStatus)
                .NotEmpty()
                .Must(s => FacultyEntityConstants.EmploymentStatuses.Contains(s, StringComparer.OrdinalIgnoreCase))
                .WithMessage("EmploymentStatus must be Active, OnLeave, Sabbatical, Resigned, Retired, or Suspended.");
            RuleFor(x => x.DateOfBirth)
                .LessThan(x => x.DateOfJoining)
                .When(x => x.DateOfBirth.HasValue)
                .WithMessage("DateOfBirth must be earlier than DateOfJoining.");
        }
    }

    public sealed class UpsertSubjectAllocationValidator : AbstractValidator<UpsertSubjectAllocationRequest>
    {
        public UpsertSubjectAllocationValidator()
        {
            RuleFor(x => x.FacultyId).GreaterThan(0);
            RuleFor(x => x.CourseId).GreaterThan(0);
            RuleFor(x => x.SectionId).GreaterThan(0);
            RuleFor(x => x.AcademicYearId).GreaterThan(0);
            RuleFor(x => x.SemesterNumber).InclusiveBetween(1, 12);
            RuleFor(x => x.WeeklyHours).GreaterThan(0m).LessThanOrEqualTo(40m);
            RuleFor(x => x.RoleType)
                .NotEmpty()
                .Must(r => FacultyEntityConstants.AllocationRoles.Contains(r, StringComparer.OrdinalIgnoreCase))
                .WithMessage("RoleType must be Primary, CoFaculty, or LabAssistant.");
            RuleFor(x => x.Remarks).MaximumLength(300);
        }
    }

    public sealed class UpsertLeaveTypeValidator : AbstractValidator<UpsertLeaveTypeRequest>
    {
        public UpsertLeaveTypeValidator()
        {
            RuleFor(x => x.LeaveCode).NotEmpty().MaximumLength(16);
            RuleFor(x => x.LeaveName).NotEmpty().MaximumLength(80);
            RuleFor(x => x.DefaultAnnualQuota).InclusiveBetween(0m, 366m);
            RuleFor(x => x.MaxConsecutiveDays).InclusiveBetween(1, 366);
        }
    }

    public sealed class UpsertLeaveBalanceValidator : AbstractValidator<UpsertLeaveBalanceRequest>
    {
        public UpsertLeaveBalanceValidator()
        {
            RuleFor(x => x.FacultyId).GreaterThan(0);
            RuleFor(x => x.AcademicYearId).GreaterThan(0);
            RuleFor(x => x.LeaveTypeId).GreaterThan(0);
            RuleFor(x => x.AllocatedDays).InclusiveBetween(0m, 366m);
            RuleFor(x => x.CarriedForwardDays).InclusiveBetween(0m, 366m);
        }
    }

    public sealed class ApplyFacultyLeaveValidator : AbstractValidator<ApplyFacultyLeaveRequest>
    {
        public ApplyFacultyLeaveValidator()
        {
            RuleFor(x => x.AcademicYearId).GreaterThan(0);
            RuleFor(x => x.LeaveTypeId).GreaterThan(0);
            RuleFor(x => x.ToDate).GreaterThanOrEqualTo(x => x.FromDate)
                .WithMessage("ToDate must be on or after FromDate.");
            RuleFor(x => x.ToDate.Date)
                .Equal(x => x.FromDate.Date)
                .When(x => x.IsHalfDay)
                .WithMessage("Half-day leave must be for a single day.");
            RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
        }
    }

    public sealed class ReviewFacultyLeaveValidator : AbstractValidator<ReviewFacultyLeaveRequest>
    {
        public ReviewFacultyLeaveValidator()
        {
            RuleFor(x => x.NewStatus)
                .NotEmpty()
                .Must(s => s is "HodApproved" or "Approved" or "Rejected" or "Cancelled")
                .WithMessage("NewStatus must be HodApproved, Approved, Rejected, or Cancelled.");
            RuleFor(x => x.ReviewerRemarks).MaximumLength(500);
        }
    }

    public sealed class SubmitFacultyFeedbackValidator : AbstractValidator<SubmitFacultyFeedbackRequest>
    {
        public SubmitFacultyFeedbackValidator()
        {
            RuleFor(x => x.FacultyId).GreaterThan(0);
            RuleFor(x => x.CourseId).GreaterThan(0);
            RuleFor(x => x.AcademicYearId).GreaterThan(0);
            RuleFor(x => x.SemesterNumber).InclusiveBetween(1, 12);
            RuleFor(x => x.TeachingClarityRating).InclusiveBetween(1, 5);
            RuleFor(x => x.PunctualityRating).InclusiveBetween(1, 5);
            RuleFor(x => x.SubjectKnowledgeRating).InclusiveBetween(1, 5);
            RuleFor(x => x.InteractionRating).InclusiveBetween(1, 5);
            RuleFor(x => x.Comments).MaximumLength(1000);
        }
    }
}
