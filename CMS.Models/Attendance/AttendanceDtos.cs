// Author: Anushka
// Date: 2026-12-03
// Purpose: Pure dependency-free DTOs and constants for Module 07 Attendance (FR-ATT-01..06, v0.4 Exam Eligibility contract).

using System;
using System.Collections.Generic;

namespace CMS.Models.Attendance
{
    public static class AttendanceConstants
    {
        public const string Present = "P";
        public const string Absent = "A";
        public const string Leave = "L";
        public const string OnDuty = "O";

        public static readonly string[] ValidStatuses = { Present, Absent, Leave, OnDuty };
        public static readonly string[] CondonationStatuses = { "Pending", "Approved", "Rejected" };
        public static readonly string[] BiometricDirections = { "IN", "OUT" };

        public const decimal DefaultShortageThresholdPercent = 75.00m;
        public const decimal DefaultCondonationMinPercent = 65.00m;
        public const int DefaultAlertCooldownHours = 168;
        public const int DefaultBiometricDebounceSeconds = 60;
    }

    public sealed class StudentRosterItemDto
    {
        public long RosterId { get; set; }
        public long StudentId { get; set; }
        public string EnrolmentNo { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public long SectionId { get; set; }
        public long AcademicYearId { get; set; }
        public string LabBatchCode { get; set; } = "ALL";
        public string? StudentEmail { get; set; }
        public string? ParentMobile { get; set; }
    }

    public sealed class AttendanceSessionSummaryDto
    {
        public long SessionId { get; set; }
        public long TimetableEntryId { get; set; }
        public long AcademicYearId { get; set; }
        public int SemesterNumber { get; set; }
        public long SectionId { get; set; }
        public string SectionCode { get; set; } = string.Empty;
        public string ProgramCode { get; set; } = string.Empty;
        public long CourseId { get; set; }
        public string CourseCode { get; set; } = string.Empty;
        public string CourseTitle { get; set; } = string.Empty;
        public long FacultyId { get; set; }
        public string FacultyName { get; set; } = string.Empty;
        public long DepartmentId { get; set; }
        public long PeriodSlotId { get; set; }
        public string SlotCode { get; set; } = string.Empty;
        public string SlotName { get; set; } = string.Empty;
        public DateTime AttendanceDate { get; set; }
        public DateTime EditWindowExpiresAtUtc { get; set; }
        public bool IsLocked { get; set; }
        public string? OverrideReason { get; set; }
        public long? OverrideApprovedByUserId { get; set; }
        public DateTime? OverrideApprovedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
        public int PresentCount { get; set; }
        public int AbsentCount { get; set; }
        public int LeaveCount { get; set; }
        public int OdCount { get; set; }
    }

    public sealed class AttendanceRecordDto
    {
        public long AttendanceRecordId { get; set; }
        public long SessionId { get; set; }
        public long StudentId { get; set; }
        public string EnrolmentNo { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string Status { get; set; } = AttendanceConstants.Present;
        public string? Remarks { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }

    public sealed class AttendanceSessionDetailDto
    {
        public AttendanceSessionSummaryDto Session { get; set; } = new AttendanceSessionSummaryDto();
        public List<AttendanceRecordDto> Records { get; set; } = new List<AttendanceRecordDto>();
    }

    public sealed class StudentAttendanceMarkInput
    {
        public long StudentId { get; set; }
        public string EnrolmentNo { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string Status { get; set; } = AttendanceConstants.Present;
        public string? Remarks { get; set; }
    }

    public sealed class CapturePeriodAttendanceRequest
    {
        public long TimetableEntryId { get; set; }
        public DateTime AttendanceDate { get; set; }
        public bool IsHodOverride { get; set; }
        public string? OverrideReason { get; set; }
        public List<StudentAttendanceMarkInput> Markings { get; set; } = new List<StudentAttendanceMarkInput>();
    }

    public sealed class CapturePeriodAttendanceResultDto
    {
        public long SessionId { get; set; }
        public int MarkedCount { get; set; }
        public int AlertsDispatchedCount { get; set; }
    }

    public sealed class StudentSubjectAttendanceDto
    {
        public long AcademicYearId { get; set; }
        public int SemesterNumber { get; set; }
        public long SectionId { get; set; }
        public string SectionCode { get; set; } = string.Empty;
        public string ProgramCode { get; set; } = string.Empty;
        public long CourseId { get; set; }
        public string CourseCode { get; set; } = string.Empty;
        public string CourseTitle { get; set; } = string.Empty;
        public long StudentId { get; set; }
        public string EnrolmentNo { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string? StudentEmail { get; set; }
        public string? ParentMobile { get; set; }
        public int TotalClasses { get; set; }
        public int PresentCount { get; set; }
        public int AbsentCount { get; set; }
        public int LeaveCount { get; set; }
        public int OdCount { get; set; }
        public decimal AttendancePercent { get; set; }
    }

    public sealed class DailyAbsenteeItemDto
    {
        public long SessionId { get; set; }
        public DateTime AttendanceDate { get; set; }
        public long SectionId { get; set; }
        public string SectionCode { get; set; } = string.Empty;
        public string ProgramCode { get; set; } = string.Empty;
        public long CourseId { get; set; }
        public string CourseCode { get; set; } = string.Empty;
        public string CourseTitle { get; set; } = string.Empty;
        public string SlotCode { get; set; } = string.Empty;
        public long StudentId { get; set; }
        public string EnrolmentNo { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string Status { get; set; } = AttendanceConstants.Absent;
        public string? Remarks { get; set; }
        public string? ParentMobile { get; set; }
    }

    public sealed class MonthlyRegisterEntryDto
    {
        public long AcademicYearId { get; set; }
        public long SectionId { get; set; }
        public string SectionCode { get; set; } = string.Empty;
        public long CourseId { get; set; }
        public string CourseCode { get; set; } = string.Empty;
        public string CourseTitle { get; set; } = string.Empty;
        public long StudentId { get; set; }
        public string EnrolmentNo { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public int TotalClasses { get; set; }
        public int PresentCount { get; set; }
        public int AbsentCount { get; set; }
        public int LeaveCount { get; set; }
        public int OdCount { get; set; }
        public decimal AttendancePercent { get; set; }
    }

    public sealed class ExamAttendanceEligibilityDto
    {
        public long AcademicYearId { get; set; }
        public int SemesterNumber { get; set; }
        public long SectionId { get; set; }
        public long StudentId { get; set; }
        public string EnrolmentNo { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public int TotalClasses { get; set; }
        public int AttendedClasses { get; set; }
        public decimal OverallPercent { get; set; }
        public bool HasApprovedCondonation { get; set; }
        public string EligibilityStatus { get; set; } = "Eligible";
    }

    public sealed class CondonationRequestDto
    {
        public long CondonationRequestId { get; set; }
        public long AcademicYearId { get; set; }
        public int SemesterNumber { get; set; }
        public long StudentId { get; set; }
        public string EnrolmentNo { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public long? CourseId { get; set; }
        public string? CourseCode { get; set; }
        public decimal CurrentPercent { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending";
        public long? ReviewedByUserId { get; set; }
        public string? ReviewerRemarks { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? ReviewedAtUtc { get; set; }
    }

    public sealed class CreateCondonationRequest
    {
        public long AcademicYearId { get; set; }
        public int SemesterNumber { get; set; }
        public long StudentId { get; set; }
        public string EnrolmentNo { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public long? CourseId { get; set; }
        public decimal CurrentPercent { get; set; }
        public string Reason { get; set; } = string.Empty;
    }

    public sealed class ReviewCondonationRequest
    {
        public string Status { get; set; } = "Approved";
        public string? ReviewerRemarks { get; set; }
    }

    public sealed class BiometricPunchInput
    {
        public string EmployeeCode { get; set; } = string.Empty;
        public string DeviceId { get; set; } = "BIO-GATE-01";
        public DateTime PunchTimeUtc { get; set; }
        public string Direction { get; set; } = "IN";
    }

    public sealed class BiometricBatchImportRequest
    {
        public string SourceFormat { get; set; } = "CSV";
        public List<BiometricPunchInput> Punches { get; set; } = new List<BiometricPunchInput>();
    }

    public sealed class BiometricImportResultDto
    {
        public int TotalReceived { get; set; }
        public int InsertedCount { get; set; }
        public int DebouncedCount { get; set; }
    }

    public sealed class BiometricPunchLogDto
    {
        public long PunchLogId { get; set; }
        public long? FacultyId { get; set; }
        public string EmployeeCode { get; set; } = string.Empty;
        public string? FacultyName { get; set; }
        public string DeviceId { get; set; } = string.Empty;
        public DateTime PunchTimeUtc { get; set; }
        public string Direction { get; set; } = "IN";
        public string SourceFormat { get; set; } = "CSV";
        public DateTime ImportedAtUtc { get; set; }
    }
}
