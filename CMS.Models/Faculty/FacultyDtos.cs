// Author: Anushka
// Date: 2026-12-02
// Purpose: Pure dependency-free DTOs, request contracts, and constants for Module 05 Faculty and Staff (FR-FAC-01..06).

using System;

namespace CMS.Models.Faculty
{
    public static class FacultyEntityConstants
    {
        public static readonly string[] EmploymentTypes = { "Permanent", "Contract", "Visiting", "Guest" };
        public static readonly string[] EmploymentStatuses = { "Active", "OnLeave", "Sabbatical", "Resigned", "Retired", "Suspended" };
        public static readonly string[] AllocationRoles = { "Primary", "CoFaculty", "LabAssistant" };
        public static readonly string[] LeaveStatuses = { "Pending", "HodApproved", "Approved", "Rejected", "Cancelled" };
        public static readonly string[] WorkloadStatuses = { "Underloaded", "Optimal", "Overloaded" };
        public static readonly string[] Genders = { "Male", "Female", "Other", "PreferNotToSay" };
    }

    public sealed class FacultyDirectoryItemDto
    {
        public long FacultyId { get; set; }
        public long DepartmentId { get; set; }
        public string DepartmentCode { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public string EmployeeCode { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Designation { get; set; } = string.Empty;
        public bool IsHod { get; set; }
        public string? OfficeRoom { get; set; }
    }

    public sealed class FacultyProfileDto
    {
        public long FacultyId { get; set; }
        public long? UserId { get; set; }
        public long DepartmentId { get; set; }
        public string DepartmentCode { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public string EmployeeCode { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string? LastName { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Gender { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public DateTime DateOfJoining { get; set; }
        public string Designation { get; set; } = string.Empty;
        public string EmploymentType { get; set; } = "Permanent";
        public string Qualification { get; set; } = string.Empty;
        public string? Specialization { get; set; }
        public decimal ExperienceYears { get; set; }
        public int MaxWeeklyHours { get; set; }
        public bool IsHod { get; set; }
        public string EmploymentStatus { get; set; } = "Active";
        public string? OfficeRoom { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }

    public sealed class UpsertFacultyProfileRequest
    {
        public long? FacultyId { get; set; }
        public long? UserId { get; set; }
        public long DepartmentId { get; set; }
        public string EmployeeCode { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string? LastName { get; set; }
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Gender { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public DateTime DateOfJoining { get; set; } = DateTime.UtcNow.Date;
        public string Designation { get; set; } = "Assistant Professor";
        public string EmploymentType { get; set; } = "Permanent";
        public string Qualification { get; set; } = string.Empty;
        public string? Specialization { get; set; }
        public decimal ExperienceYears { get; set; }
        public int MaxWeeklyHours { get; set; } = 18;
        public bool IsHod { get; set; }
        public string EmploymentStatus { get; set; } = "Active";
        public string? OfficeRoom { get; set; }
    }

    public sealed class SubjectAllocationDto
    {
        public long SubjectAllocationId { get; set; }
        public long FacultyId { get; set; }
        public string EmployeeCode { get; set; } = string.Empty;
        public string FacultyName { get; set; } = string.Empty;
        public string Designation { get; set; } = string.Empty;
        public long DepartmentId { get; set; }
        public string DepartmentCode { get; set; } = string.Empty;
        public long CourseId { get; set; }
        public string CourseCode { get; set; } = string.Empty;
        public string CourseTitle { get; set; } = string.Empty;
        public string CourseType { get; set; } = string.Empty;
        public decimal Credits { get; set; }
        public long SectionId { get; set; }
        public string SectionCode { get; set; } = string.Empty;
        public string ProgramCode { get; set; } = string.Empty;
        public long AcademicYearId { get; set; }
        public string YearCode { get; set; } = string.Empty;
        public long? SemesterId { get; set; }
        public int SemesterNumber { get; set; }
        public string RoleType { get; set; } = "Primary";
        public decimal WeeklyHours { get; set; }
        public long? AllocatedByUserId { get; set; }
        public string? Remarks { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }

    public sealed class UpsertSubjectAllocationRequest
    {
        public long? SubjectAllocationId { get; set; }
        public long FacultyId { get; set; }
        public long CourseId { get; set; }
        public long SectionId { get; set; }
        public long AcademicYearId { get; set; }
        public long? SemesterId { get; set; }
        public int SemesterNumber { get; set; } = 1;
        public string RoleType { get; set; } = "Primary";
        public decimal WeeklyHours { get; set; } = 4.0m;
        public string? Remarks { get; set; }
        public bool IsActive { get; set; } = true;
        public bool AllowOverload { get; set; }
    }

    public sealed class UpdateAllocationStatusRequest
    {
        public bool IsActive { get; set; }
    }

    public sealed class LeaveTypeDto
    {
        public long LeaveTypeId { get; set; }
        public string LeaveCode { get; set; } = string.Empty;
        public string LeaveName { get; set; } = string.Empty;
        public decimal DefaultAnnualQuota { get; set; }
        public bool IsPaid { get; set; }
        public bool AllowCarryForward { get; set; }
        public int MaxConsecutiveDays { get; set; }
        public bool RequiresDocument { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }

    public sealed class UpsertLeaveTypeRequest
    {
        public long? LeaveTypeId { get; set; }
        public string LeaveCode { get; set; } = string.Empty;
        public string LeaveName { get; set; } = string.Empty;
        public decimal DefaultAnnualQuota { get; set; } = 12.0m;
        public bool IsPaid { get; set; } = true;
        public bool AllowCarryForward { get; set; }
        public int MaxConsecutiveDays { get; set; } = 30;
        public bool RequiresDocument { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public sealed class LeaveBalanceDto
    {
        public long LeaveBalanceId { get; set; }
        public long FacultyId { get; set; }
        public string EmployeeCode { get; set; } = string.Empty;
        public string FacultyName { get; set; } = string.Empty;
        public long DepartmentId { get; set; }
        public string DepartmentCode { get; set; } = string.Empty;
        public long AcademicYearId { get; set; }
        public string YearCode { get; set; } = string.Empty;
        public long LeaveTypeId { get; set; }
        public string LeaveCode { get; set; } = string.Empty;
        public string LeaveName { get; set; } = string.Empty;
        public bool IsPaid { get; set; }
        public decimal AllocatedDays { get; set; }
        public decimal CarriedForwardDays { get; set; }
        public decimal UsedDays { get; set; }
        public decimal PendingDays { get; set; }
        public decimal RemainingDays { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }

    public sealed class UpsertLeaveBalanceRequest
    {
        public long FacultyId { get; set; }
        public long AcademicYearId { get; set; }
        public long LeaveTypeId { get; set; }
        public decimal AllocatedDays { get; set; }
        public decimal CarriedForwardDays { get; set; }
    }

    public sealed class FacultyLeaveRequestDto
    {
        public long LeaveRequestId { get; set; }
        public long FacultyId { get; set; }
        public string EmployeeCode { get; set; } = string.Empty;
        public string FacultyName { get; set; } = string.Empty;
        public string? FacultyEmail { get; set; }
        public string Designation { get; set; } = string.Empty;
        public long DepartmentId { get; set; }
        public string DepartmentCode { get; set; } = string.Empty;
        public long AcademicYearId { get; set; }
        public string YearCode { get; set; } = string.Empty;
        public long LeaveTypeId { get; set; }
        public string LeaveCode { get; set; } = string.Empty;
        public string LeaveName { get; set; } = string.Empty;
        public bool IsPaid { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public decimal TotalDays { get; set; }
        public bool IsHalfDay { get; set; }
        public string Reason { get; set; } = string.Empty;
        public long? SubstituteFacultyId { get; set; }
        public string? SubstituteFacultyName { get; set; }
        public string Status { get; set; } = "Pending";
        public DateTime AppliedAtUtc { get; set; }
        public long? ReviewedByUserId { get; set; }
        public string? ReviewedByRole { get; set; }
        public string? ReviewerRemarks { get; set; }
        public DateTime? ReviewedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }

    public sealed class ApplyFacultyLeaveRequest
    {
        public long FacultyId { get; set; }
        public long AcademicYearId { get; set; }
        public long LeaveTypeId { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public bool IsHalfDay { get; set; }
        public string Reason { get; set; } = string.Empty;
        public long? SubstituteFacultyId { get; set; }
    }

    public sealed class ReviewFacultyLeaveRequest
    {
        public string NewStatus { get; set; } = string.Empty;
        public string? ReviewerRemarks { get; set; }
    }

    public sealed class FacultyWorkloadItemDto
    {
        public long FacultyId { get; set; }
        public string EmployeeCode { get; set; } = string.Empty;
        public string FacultyName { get; set; } = string.Empty;
        public string Designation { get; set; } = string.Empty;
        public long DepartmentId { get; set; }
        public string DepartmentCode { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public long AcademicYearId { get; set; }
        public string YearCode { get; set; } = string.Empty;
        public int MaxWeeklyHours { get; set; }
        public int AllocatedCoursesCount { get; set; }
        public int AllocatedSectionsCount { get; set; }
        public decimal TheoryHoursPerWeek { get; set; }
        public decimal LabHoursPerWeek { get; set; }
        public decimal TotalWeeklyHours { get; set; }
        public decimal UtilizationPercent { get; set; }
        public string WorkloadStatus { get; set; } = "Underloaded";
    }

    public sealed class FacultyPayrollMonthlyDto
    {
        public long FacultyId { get; set; }
        public string EmployeeCode { get; set; } = string.Empty;
        public string FacultyName { get; set; } = string.Empty;
        public string DepartmentCode { get; set; } = string.Empty;
        public string Designation { get; set; } = string.Empty;
        public string EmploymentType { get; set; } = string.Empty;
        public DateTime MonthStart { get; set; }
        public DateTime MonthEnd { get; set; }
        public int TotalCalendarDays { get; set; }
        public int HolidayDays { get; set; }
        public int WorkingDays { get; set; }
        public decimal PaidLeaveDays { get; set; }
        public decimal UnpaidLeaveDays { get; set; }
        public decimal PendingLeaveDays { get; set; }
        public decimal PayableDays { get; set; }
    }

    public sealed class SubmitFacultyFeedbackRequest
    {
        public long FacultyId { get; set; }
        public long CourseId { get; set; }
        public long? SectionId { get; set; }
        public long AcademicYearId { get; set; }
        public int SemesterNumber { get; set; } = 1;
        public int TeachingClarityRating { get; set; } = 5;
        public int PunctualityRating { get; set; } = 5;
        public int SubjectKnowledgeRating { get; set; } = 5;
        public int InteractionRating { get; set; } = 5;
        public string? Comments { get; set; }
    }

    public sealed class FacultyFeedbackSummaryDto
    {
        public long FacultyId { get; set; }
        public string EmployeeCode { get; set; } = string.Empty;
        public string FacultyName { get; set; } = string.Empty;
        public string DepartmentCode { get; set; } = string.Empty;
        public long CourseId { get; set; }
        public string CourseCode { get; set; } = string.Empty;
        public string CourseTitle { get; set; } = string.Empty;
        public long AcademicYearId { get; set; }
        public string YearCode { get; set; } = string.Empty;
        public int SemesterNumber { get; set; }
        public int ResponseCount { get; set; }
        public decimal AvgTeachingClarity { get; set; }
        public decimal AvgPunctuality { get; set; }
        public decimal AvgSubjectKnowledge { get; set; }
        public decimal AvgInteraction { get; set; }
        public decimal OverallAverageRating { get; set; }
    }

    public sealed class FacultyFeedbackCommentDto
    {
        public long FeedbackId { get; set; }
        public long FacultyId { get; set; }
        public long CourseId { get; set; }
        public string CourseCode { get; set; } = string.Empty;
        public string CourseTitle { get; set; } = string.Empty;
        public int SemesterNumber { get; set; }
        public decimal OverallRating { get; set; }
        public string Comments { get; set; } = string.Empty;
        public DateTime SubmittedAtUtc { get; set; }
    }
}
