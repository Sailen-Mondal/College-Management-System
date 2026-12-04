// Author: Anushka
// Date: 2026-12-03
// Purpose: FluentValidation rules for Module 08 Examinations and Results API payloads.

using CMS.Models.Exams;
using FluentValidation;

namespace CMS.Api.Controllers.Exams
{
    public sealed class UpsertDateSheetValidator : AbstractValidator<UpsertExamDateSheetRequest>
    {
        public UpsertDateSheetValidator()
        {
            RuleFor(x => x.ExamCycleId).GreaterThan(0);
            RuleFor(x => x.ExamTypeId).GreaterThan(0);
            RuleFor(x => x.CourseId).GreaterThan(0);
            RuleFor(x => x.SessionSlot).NotEmpty().Must(s => ExamConstants.SessionSlots.Contains(s, StringComparer.OrdinalIgnoreCase));
        }
    }

    public sealed class SaveExamMarkValidator : AbstractValidator<SaveExamMarkRequest>
    {
        public SaveExamMarkValidator()
        {
            RuleFor(x => x.ExamCycleId).GreaterThan(0);
            RuleFor(x => x.ExamTypeId).GreaterThan(0);
            RuleFor(x => x.CourseId).GreaterThan(0);
            RuleFor(x => x.StudentId).GreaterThan(0);
            RuleFor(x => x.MarksObtained).GreaterThanOrEqualTo(0m);
        }
    }
}
