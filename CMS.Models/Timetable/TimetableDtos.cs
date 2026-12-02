// Author: Anushka
// Date: 2026-12-02
// Purpose: Pure dependency-free DTOs, request contracts, and domain constants for Module 06 Timetable (FR-TT-01..04).

using System;
using System.Collections.Generic;

namespace CMS.Models.Timetable
{
    public static class TimetableEntityConstants
    {
        public static readonly string[] RoomTypes = { "Classroom", "Lab", "SeminarHall", "DrawingHall", "Auditorium" };
        public static readonly string[] SessionTypes = { "Theory", "Lab", "Tutorial", "Elective", "Project" };
        public static readonly string[] LabBatchCodes = { "ALL", "A", "B", "C" };
        public static readonly string[] SubstituteStatuses = { "Assigned", "Confirmed", "Completed", "Cancelled" };
        public static readonly string[] PdfViewTypes = { "section", "faculty", "room" };

        public const string ClashFaculty = "FACULTY_CLASH";
        public const string ClashRoom = "ROOM_CLASH";
        public const string ClashSectionBatch = "SECTION_BATCH_CLASH";
        public const string ClashElectiveCohort = "ELECTIVE_COHORT_CLASH";
        public const string ClashSubstituteSlot = "SUBSTITUTE_SLOT_CLASH";

        public static string GetDayName(int dayOfWeek)
        {
            switch (dayOfWeek)
            {
                case 1: return "Monday";
                case 2: return "Tuesday";
                case 3: return "Wednesday";
                case 4: return "Thursday";
                case 5: return "Friday";
                case 6: return "Saturday";
                case 7: return "Sunday";
                default: return "Day " + dayOfWeek.ToString();
            }
        }

        public static string GetShortDayName(int dayOfWeek)
        {
            switch (dayOfWeek)
            {
                case 1: return "Mon";
                case 2: return "Tue";
                case 3: return "Wed";
                case 4: return "Thu";
                case 5: return "Fri";
                case 6: return "Sat";
                case 7: return "Sun";
                default: return "D" + dayOfWeek.ToString();
            }
        }
    }

    public sealed class PeriodSlotDto
    {
        public long PeriodSlotId { get; set; }
        public long? AcademicYearId { get; set; }
        public string? YearCode { get; set; }
        public string SlotCode { get; set; } = string.Empty;
        public string SlotName { get; set; } = string.Empty;
        public string ShiftName { get; set; } = "Day";
        public int PeriodNumber { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public bool IsBreak { get; set; }
        public string WorkingDaysCsv { get; set; } = "1,2,3,4,5,6";
        public bool IsActive { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }

    public sealed class UpsertPeriodSlotRequest
    {
        public long? PeriodSlotId { get; set; }
        public long? AcademicYearId { get; set; }
        public string SlotCode { get; set; } = string.Empty;
        public string SlotName { get; set; } = string.Empty;
        public string ShiftName { get; set; } = "Day";
        public int PeriodNumber { get; set; } = 1;
        public TimeSpan StartTime { get; set; } = new TimeSpan(9, 30, 0);
        public TimeSpan EndTime { get; set; } = new TimeSpan(10, 25, 0);
        public bool IsBreak { get; set; }
        public string WorkingDaysCsv { get; set; } = "1,2,3,4,5,6";
        public bool IsActive { get; set; } = true;
    }

    public sealed class RoomDto
    {
        public long RoomId { get; set; }
        public long? DepartmentId { get; set; }
        public string? DepartmentCode { get; set; }
        public string? DepartmentName { get; set; }
        public string RoomCode { get; set; } = string.Empty;
        public string RoomName { get; set; } = string.Empty;
        public string BuildingName { get; set; } = string.Empty;
        public string? FloorLabel { get; set; }
        public string RoomType { get; set; } = "Classroom";
        public int Capacity { get; set; }
        public bool HasProjector { get; set; }
        public bool HasComputers { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }

    public sealed class UpsertRoomRequest
    {
        public long? RoomId { get; set; }
        public long? DepartmentId { get; set; }
        public string RoomCode { get; set; } = string.Empty;
        public string RoomName { get; set; } = string.Empty;
        public string BuildingName { get; set; } = "Main Academic Block";
        public string? FloorLabel { get; set; }
        public string RoomType { get; set; } = "Classroom";
        public int Capacity { get; set; } = 60;
        public bool HasProjector { get; set; } = true;
        public bool HasComputers { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public sealed class SectionLookupDto
    {
        public long SectionId { get; set; }
        public long ProgramId { get; set; }
        public long DepartmentId { get; set; }
        public string DepartmentCode { get; set; } = string.Empty;
        public string ProgramCode { get; set; } = string.Empty;
        public string ProgramName { get; set; } = string.Empty;
        public long AcademicYearId { get; set; }
        public string YearCode { get; set; } = string.Empty;
        public int SemesterNumber { get; set; }
        public string SectionCode { get; set; } = string.Empty;
        public string? BatchLabel { get; set; }
        public int MaxStrength { get; set; }
        public bool IsActive { get; set; }
    }

    public sealed class TimetableEntryDto
    {
        public long TimetableEntryId { get; set; }
        public long AcademicYearId { get; set; }
        public string YearCode { get; set; } = string.Empty;
        public long? SemesterId { get; set; }
        public int SemesterNumber { get; set; }
        public long SectionId { get; set; }
        public string SectionCode { get; set; } = string.Empty;
        public long ProgramId { get; set; }
        public string ProgramCode { get; set; } = string.Empty;
        public long DepartmentId { get; set; }
        public string DepartmentCode { get; set; } = string.Empty;
        public long CourseId { get; set; }
        public string CourseCode { get; set; } = string.Empty;
        public string CourseTitle { get; set; } = string.Empty;
        public string CourseType { get; set; } = string.Empty;
        public long FacultyId { get; set; }
        public string FacultyEmployeeCode { get; set; } = string.Empty;
        public string FacultyName { get; set; } = string.Empty;
        public string? FacultyEmail { get; set; }
        public long RoomId { get; set; }
        public string RoomCode { get; set; } = string.Empty;
        public string RoomName { get; set; } = string.Empty;
        public string RoomType { get; set; } = string.Empty;
        public long PeriodSlotId { get; set; }
        public string SlotCode { get; set; } = string.Empty;
        public string SlotName { get; set; } = string.Empty;
        public int PeriodNumber { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public int DayOfWeek { get; set; }
        public string DayName => TimetableEntityConstants.GetDayName(DayOfWeek);
        public string SessionType { get; set; } = "Theory";
        public string LabBatchCode { get; set; } = "ALL";
        public string? ElectiveGroupCode { get; set; }
        public DateTime? EffectiveFrom { get; set; }
        public DateTime? EffectiveTo { get; set; }
        public string? Remarks { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }

    public sealed class UpsertTimetableEntryRequest
    {
        public long? TimetableEntryId { get; set; }
        public long AcademicYearId { get; set; }
        public long? SemesterId { get; set; }
        public int SemesterNumber { get; set; } = 1;
        public long SectionId { get; set; }
        public long CourseId { get; set; }
        public long FacultyId { get; set; }
        public long RoomId { get; set; }
        public long PeriodSlotId { get; set; }
        public int DayOfWeek { get; set; } = 1;
        public string SessionType { get; set; } = "Theory";
        public string LabBatchCode { get; set; } = "ALL";
        public string? ElectiveGroupCode { get; set; }
        public DateTime? EffectiveFrom { get; set; }
        public DateTime? EffectiveTo { get; set; }
        public string? Remarks { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public sealed class UpdateTimetableEntryStatusRequest
    {
        public bool IsActive { get; set; }
    }

    public sealed class TimetableClashItemDto
    {
        public string ClashType { get; set; } = string.Empty;
        public long ConflictingEntryId { get; set; }
        public string Description { get; set; } = string.Empty;
    }

    public sealed class TimetableClashCheckResultDto
    {
        public bool HasClashes { get; set; }
        public List<TimetableClashItemDto> Clashes { get; set; } = new List<TimetableClashItemDto>();
    }

    public sealed class TimetableSubstituteDto
    {
        public long SubstituteAssignmentId { get; set; }
        public long TimetableEntryId { get; set; }
        public long? LeaveRequestId { get; set; }
        public DateTime SubstitutionDate { get; set; }
        public long AcademicYearId { get; set; }
        public string YearCode { get; set; } = string.Empty;
        public int SemesterNumber { get; set; }
        public long SectionId { get; set; }
        public string SectionCode { get; set; } = string.Empty;
        public string ProgramCode { get; set; } = string.Empty;
        public long DepartmentId { get; set; }
        public string DepartmentCode { get; set; } = string.Empty;
        public long CourseId { get; set; }
        public string CourseCode { get; set; } = string.Empty;
        public string CourseTitle { get; set; } = string.Empty;
        public long RoomId { get; set; }
        public string RoomCode { get; set; } = string.Empty;
        public long PeriodSlotId { get; set; }
        public string SlotCode { get; set; } = string.Empty;
        public string SlotName { get; set; } = string.Empty;
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public int DayOfWeek { get; set; }
        public string LabBatchCode { get; set; } = "ALL";
        public long OriginalFacultyId { get; set; }
        public string OriginalFacultyName { get; set; } = string.Empty;
        public long SubstituteFacultyId { get; set; }
        public string SubstituteFacultyName { get; set; } = string.Empty;
        public string? SubstituteFacultyEmail { get; set; }
        public string Status { get; set; } = "Assigned";
        public string? Remarks { get; set; }
        public long? AssignedByUserId { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }

    public sealed class AssignSubstituteRequest
    {
        public long TimetableEntryId { get; set; }
        public DateTime SubstitutionDate { get; set; }
        public long SubstituteFacultyId { get; set; }
        public long? LeaveRequestId { get; set; }
        public string? Remarks { get; set; }
    }

    public sealed class UpdateSubstituteStatusRequest
    {
        public string Status { get; set; } = string.Empty;
        public string? Remarks { get; set; }
    }

    public sealed class AvailableSubstituteDto
    {
        public long FacultyId { get; set; }
        public string EmployeeCode { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Designation { get; set; } = string.Empty;
        public long DepartmentId { get; set; }
        public string DepartmentCode { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }
}
