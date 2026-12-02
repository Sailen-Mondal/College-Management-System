// Author: Anushka
// Date: 2026-12-02
// Purpose: FluentValidation validators for Module 06 Timetable API request payloads (FR-TT-01..04).

using CMS.Models.Timetable;
using FluentValidation;

namespace CMS.Api.Controllers.Timetable
{
    public sealed class UpsertPeriodSlotValidator : AbstractValidator<UpsertPeriodSlotRequest>
    {
        public UpsertPeriodSlotValidator()
        {
            RuleFor(x => x.SlotCode).NotEmpty().MaximumLength(16);
            RuleFor(x => x.SlotName).NotEmpty().MaximumLength(80);
            RuleFor(x => x.ShiftName).NotEmpty().MaximumLength(32);
            RuleFor(x => x.PeriodNumber).InclusiveBetween(1, 20);
            RuleFor(x => x.EndTime)
                .GreaterThan(x => x.StartTime)
                .WithMessage("EndTime must be later than StartTime.");
            RuleFor(x => x.WorkingDaysCsv).NotEmpty().MaximumLength(32);
        }
    }

    public sealed class UpsertRoomValidator : AbstractValidator<UpsertRoomRequest>
    {
        public UpsertRoomValidator()
        {
            RuleFor(x => x.RoomCode).NotEmpty().MaximumLength(32);
            RuleFor(x => x.RoomName).NotEmpty().MaximumLength(120);
            RuleFor(x => x.BuildingName).NotEmpty().MaximumLength(80);
            RuleFor(x => x.FloorLabel).MaximumLength(32);
            RuleFor(x => x.RoomType)
                .NotEmpty()
                .Must(t => TimetableEntityConstants.RoomTypes.Contains(t, StringComparer.OrdinalIgnoreCase))
                .WithMessage("RoomType must be Classroom, Lab, SeminarHall, DrawingHall, or Auditorium.");
            RuleFor(x => x.Capacity).InclusiveBetween(1, 1000);
        }
    }

    public sealed class UpsertTimetableEntryValidator : AbstractValidator<UpsertTimetableEntryRequest>
    {
        public UpsertTimetableEntryValidator()
        {
            RuleFor(x => x.AcademicYearId).GreaterThan(0);
            RuleFor(x => x.SemesterNumber).InclusiveBetween(1, 12);
            RuleFor(x => x.SectionId).GreaterThan(0);
            RuleFor(x => x.CourseId).GreaterThan(0);
            RuleFor(x => x.FacultyId).GreaterThan(0);
            RuleFor(x => x.RoomId).GreaterThan(0);
            RuleFor(x => x.PeriodSlotId).GreaterThan(0);
            RuleFor(x => x.DayOfWeek).InclusiveBetween(1, 7);
            RuleFor(x => x.SessionType)
                .NotEmpty()
                .Must(s => TimetableEntityConstants.SessionTypes.Contains(s, StringComparer.OrdinalIgnoreCase))
                .WithMessage("SessionType must be Theory, Lab, Tutorial, Elective, or Project.");
            RuleFor(x => x.LabBatchCode)
                .NotEmpty()
                .Must(b => TimetableEntityConstants.LabBatchCodes.Contains(b, StringComparer.OrdinalIgnoreCase))
                .WithMessage("LabBatchCode must be ALL, A, B, or C.");
            RuleFor(x => x.ElectiveGroupCode).MaximumLength(32);
            RuleFor(x => x.EffectiveTo)
                .GreaterThanOrEqualTo(x => x.EffectiveFrom!.Value)
                .When(x => x.EffectiveFrom.HasValue && x.EffectiveTo.HasValue)
                .WithMessage("EffectiveTo cannot be earlier than EffectiveFrom.");
            RuleFor(x => x.Remarks).MaximumLength(300);
        }
    }

    public sealed class AssignSubstituteValidator : AbstractValidator<AssignSubstituteRequest>
    {
        public AssignSubstituteValidator()
        {
            RuleFor(x => x.TimetableEntryId).GreaterThan(0);
            RuleFor(x => x.SubstituteFacultyId).GreaterThan(0);
            RuleFor(x => x.SubstitutionDate).NotEmpty();
            RuleFor(x => x.Remarks).MaximumLength(300);
        }
    }

    public sealed class UpdateSubstituteStatusValidator : AbstractValidator<UpdateSubstituteStatusRequest>
    {
        public UpdateSubstituteStatusValidator()
        {
            RuleFor(x => x.Status)
                .NotEmpty()
                .Must(s => s is "Confirmed" or "Completed" or "Cancelled")
                .WithMessage("Status must be Confirmed, Completed, or Cancelled.");
            RuleFor(x => x.Remarks).MaximumLength(300);
        }
    }
}
