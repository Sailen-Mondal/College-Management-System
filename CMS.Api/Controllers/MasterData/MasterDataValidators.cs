// Author: Anushka
// Date: 2026-12-02
// Purpose: FluentValidation validators for Master Data API request payloads (FR-MST-01..04).

using CMS.Models.MasterData;
using FluentValidation;

namespace CMS.Api.Controllers.MasterData
{
    public sealed class UpsertInstitutionProfileValidator : AbstractValidator<UpsertInstitutionProfileRequest>
    {
        public UpsertInstitutionProfileValidator()
        {
            RuleFor(x => x.InstitutionCode).NotEmpty().MaximumLength(32);
            RuleFor(x => x.InstitutionName).NotEmpty().MaximumLength(200);
            RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
            RuleFor(x => x.DefaultCurrency).NotEmpty().MaximumLength(8);
            RuleFor(x => x.DateDisplayFormat).NotEmpty().MaximumLength(32);
        }
    }

    public sealed class UpsertAcademicYearValidator : AbstractValidator<UpsertAcademicYearRequest>
    {
        public UpsertAcademicYearValidator()
        {
            RuleFor(x => x.YearCode).NotEmpty().MaximumLength(32);
            RuleFor(x => x.YearName).NotEmpty().MaximumLength(100);
            RuleFor(x => x.EndDate).GreaterThan(x => x.StartDate)
                .WithMessage("EndDate must be after StartDate.");
            RuleFor(x => x.LifecycleState)
                .Must(s => AcademicYearLifecycleStates.All.Contains(s, StringComparer.OrdinalIgnoreCase))
                .WithMessage("LifecycleState must be one of Draft, AdmissionsOpen, AcademicActive, Closing, Archived.");
        }
    }

    public sealed class UpdateAcademicYearStateValidator : AbstractValidator<UpdateAcademicYearStateRequest>
    {
        public UpdateAcademicYearStateValidator()
        {
            RuleFor(x => x.LifecycleState)
                .NotEmpty()
                .Must(s => AcademicYearLifecycleStates.All.Contains(s, StringComparer.OrdinalIgnoreCase))
                .WithMessage("LifecycleState must be one of Draft, AdmissionsOpen, AcademicActive, Closing, Archived.");
        }
    }

    public sealed class UpsertSemesterValidator : AbstractValidator<UpsertSemesterRequest>
    {
        public UpsertSemesterValidator()
        {
            RuleFor(x => x.AcademicYearId).GreaterThan(0);
            RuleFor(x => x.SemesterNumber).InclusiveBetween(1, 12);
            RuleFor(x => x.SemesterName).NotEmpty().MaximumLength(64);
            RuleFor(x => x.EndDate).GreaterThan(x => x.StartDate);
        }
    }

    public sealed class UpsertDepartmentValidator : AbstractValidator<UpsertDepartmentRequest>
    {
        public UpsertDepartmentValidator()
        {
            RuleFor(x => x.DepartmentCode).NotEmpty().MaximumLength(32);
            RuleFor(x => x.DepartmentName).NotEmpty().MaximumLength(150);
            RuleFor(x => x.ShortName).MaximumLength(32);
        }
    }

    public sealed class UpsertProgramValidator : AbstractValidator<UpsertProgramRequest>
    {
        public UpsertProgramValidator()
        {
            RuleFor(x => x.DepartmentId).GreaterThan(0);
            RuleFor(x => x.ProgramCode).NotEmpty().MaximumLength(32);
            RuleFor(x => x.ProgramName).NotEmpty().MaximumLength(150);
            RuleFor(x => x.DegreeLevel)
                .NotEmpty()
                .Must(l => MasterEntityConstants.DegreeLevels.Contains(l, StringComparer.OrdinalIgnoreCase));
            RuleFor(x => x.DurationYears).InclusiveBetween(1, 6);
            RuleFor(x => x.TotalSemesters).InclusiveBetween(1, 12);
            RuleFor(x => x.IntakeCapacity).GreaterThanOrEqualTo(0);
        }
    }

    public sealed class UpsertCourseValidator : AbstractValidator<UpsertCourseRequest>
    {
        public UpsertCourseValidator()
        {
            RuleFor(x => x.DepartmentId).GreaterThan(0);
            RuleFor(x => x.CourseCode).NotEmpty().MaximumLength(32);
            RuleFor(x => x.CourseTitle).NotEmpty().MaximumLength(200);
            RuleFor(x => x.CourseType)
                .NotEmpty()
                .Must(t => MasterEntityConstants.CourseTypes.Contains(t, StringComparer.OrdinalIgnoreCase));
            RuleFor(x => x.SemesterNumber).InclusiveBetween(1, 12);
            RuleFor(x => x.Credits).InclusiveBetween(0m, 20m);
            RuleFor(x => x.MaxInternalMarks).GreaterThanOrEqualTo(0);
            RuleFor(x => x.MaxExternalMarks).GreaterThanOrEqualTo(0);
        }
    }

    public sealed class UpsertSectionValidator : AbstractValidator<UpsertSectionRequest>
    {
        public UpsertSectionValidator()
        {
            RuleFor(x => x.ProgramId).GreaterThan(0);
            RuleFor(x => x.AcademicYearId).GreaterThan(0);
            RuleFor(x => x.SemesterNumber).InclusiveBetween(1, 12);
            RuleFor(x => x.SectionCode).NotEmpty().MaximumLength(32);
            RuleFor(x => x.MaxStrength).InclusiveBetween(1, 500);
        }
    }

    public sealed class UpsertRegulationValidator : AbstractValidator<UpsertRegulationRequest>
    {
        public UpsertRegulationValidator()
        {
            RuleFor(x => x.ProgramId).GreaterThan(0);
            RuleFor(x => x.RegulationCode).NotEmpty().MaximumLength(32);
            RuleFor(x => x.RegulationName).NotEmpty().MaximumLength(150);
            RuleFor(x => x.EffectiveFromYear).InclusiveBetween(2000, 2100);
            RuleFor(x => x.MinAttendancePercent).InclusiveBetween(0m, 100m);
            RuleFor(x => x.CondonationMinPercent)
                .InclusiveBetween(0m, 100m)
                .LessThanOrEqualTo(x => x.MinAttendancePercent);
            RuleFor(x => x.PassMinTotalPercent).InclusiveBetween(0m, 100m);
        }
    }

    public sealed class UpsertGradingSchemeEntryValidator : AbstractValidator<UpsertGradingSchemeEntryRequest>
    {
        public UpsertGradingSchemeEntryValidator()
        {
            RuleFor(x => x.RegulationId).GreaterThan(0);
            RuleFor(x => x.GradeLetter).NotEmpty().MaximumLength(8);
            RuleFor(x => x.GradePoint).InclusiveBetween(0m, 10m);
            RuleFor(x => x.MinPercent).InclusiveBetween(0m, 100m);
            RuleFor(x => x.MaxPercent)
                .InclusiveBetween(0m, 100m)
                .GreaterThanOrEqualTo(x => x.MinPercent);
        }
    }

    public sealed class UpsertFeeHeadValidator : AbstractValidator<UpsertFeeHeadRequest>
    {
        public UpsertFeeHeadValidator()
        {
            RuleFor(x => x.FeeHeadCode).NotEmpty().MaximumLength(32);
            RuleFor(x => x.FeeHeadName).NotEmpty().MaximumLength(128);
            RuleFor(x => x.Category)
                .NotEmpty()
                .Must(c => MasterEntityConstants.FeeHeadCategories.Contains(c, StringComparer.OrdinalIgnoreCase));
        }
    }

    public sealed class UpsertHolidayValidator : AbstractValidator<UpsertHolidayRequest>
    {
        public UpsertHolidayValidator()
        {
            RuleFor(x => x.AcademicYearId).GreaterThan(0);
            RuleFor(x => x.HolidayName).NotEmpty().MaximumLength(150);
            RuleFor(x => x.HolidayType)
                .NotEmpty()
                .Must(t => MasterEntityConstants.HolidayTypes.Contains(t, StringComparer.OrdinalIgnoreCase));
        }
    }
}
