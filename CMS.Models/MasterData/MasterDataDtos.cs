// Author: Anushka
// Date: 2026-12-02
// Purpose: Pure dependency-free DTOs and constants for Module 02 Master Data (FR-MST-01..05, CR #2).

using System;
using System.Collections.Generic;

namespace CMS.Models.MasterData
{
    public static class AcademicYearLifecycleStates
    {
        public const string Draft = "Draft";
        public const string AdmissionsOpen = "AdmissionsOpen";
        public const string AcademicActive = "AcademicActive";
        public const string Closing = "Closing";
        public const string Archived = "Archived";

        public static readonly string[] All =
        {
            Draft,
            AdmissionsOpen,
            AcademicActive,
            Closing,
            Archived
        };
    }

    public static class MasterEntityConstants
    {
        public static readonly string[] DegreeLevels = { "UG", "PG", "DIPLOMA", "PHD" };
        public static readonly string[] CourseTypes = { "Theory", "Lab", "Project", "Elective" };
        public static readonly string[] FeeHeadCategories = { "Tuition", "Exam", "Hostel", "Transport", "Library", "Misc" };
        public static readonly string[] HolidayTypes = { "National", "State", "Institutional", "ExamBreak" };
        public static readonly string[] BulkImportEntities = { "departments", "programs", "courses", "fee-heads", "holidays" };
    }

    public sealed class InstitutionProfileDto
    {
        public long InstitutionId { get; set; }
        public string InstitutionCode { get; set; } = string.Empty;
        public string InstitutionName { get; set; } = string.Empty;
        public string? ShortName { get; set; }
        public string? AffiliationNo { get; set; }
        public string? AicteCode { get; set; }
        public string? WebsiteUrl { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? AddressLine1 { get; set; }
        public string? City { get; set; }
        public string? State { get; set; }
        public string? PinCode { get; set; }
        public string? LogoRelativePath { get; set; }
        public string DefaultCurrency { get; set; } = "INR";
        public string DateDisplayFormat { get; set; } = "dd-MMM-yyyy";
        public DateTime UpdatedAtUtc { get; set; }
    }

    public sealed class UpsertInstitutionProfileRequest
    {
        public string InstitutionCode { get; set; } = string.Empty;
        public string InstitutionName { get; set; } = string.Empty;
        public string? ShortName { get; set; }
        public string? AffiliationNo { get; set; }
        public string? AicteCode { get; set; }
        public string? WebsiteUrl { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? AddressLine1 { get; set; }
        public string? City { get; set; }
        public string? State { get; set; }
        public string? PinCode { get; set; }
        public string? LogoRelativePath { get; set; }
        public string DefaultCurrency { get; set; } = "INR";
        public string DateDisplayFormat { get; set; } = "dd-MMM-yyyy";
    }

    public sealed class AcademicYearDto
    {
        public long AcademicYearId { get; set; }
        public string YearCode { get; set; } = string.Empty;
        public string YearName { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string LifecycleState { get; set; } = AcademicYearLifecycleStates.Draft;
        public bool IsCurrentDefault { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }

    public sealed class UpsertAcademicYearRequest
    {
        public long? AcademicYearId { get; set; }
        public string YearCode { get; set; } = string.Empty;
        public string YearName { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string LifecycleState { get; set; } = AcademicYearLifecycleStates.Draft;
        public bool IsCurrentDefault { get; set; }
    }

    public sealed class UpdateAcademicYearStateRequest
    {
        public string LifecycleState { get; set; } = string.Empty;
        public bool? IsCurrentDefault { get; set; }
    }

    public sealed class SemesterDto
    {
        public long SemesterId { get; set; }
        public long AcademicYearId { get; set; }
        public int SemesterNumber { get; set; }
        public string SemesterName { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public bool IsActive { get; set; }
    }

    public sealed class UpsertSemesterRequest
    {
        public long? SemesterId { get; set; }
        public long AcademicYearId { get; set; }
        public int SemesterNumber { get; set; }
        public string SemesterName { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public sealed class DepartmentDto
    {
        public long DepartmentId { get; set; }
        public string DepartmentCode { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public string? ShortName { get; set; }
        public bool IsAcademic { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }

    public sealed class UpsertDepartmentRequest
    {
        public long? DepartmentId { get; set; }
        public string DepartmentCode { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public string? ShortName { get; set; }
        public bool IsAcademic { get; set; } = true;
        public bool IsActive { get; set; } = true;
    }

    public sealed class ProgramDto
    {
        public long ProgramId { get; set; }
        public long DepartmentId { get; set; }
        public string DepartmentCode { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public string ProgramCode { get; set; } = string.Empty;
        public string ProgramName { get; set; } = string.Empty;
        public string DegreeLevel { get; set; } = "UG";
        public int DurationYears { get; set; }
        public int TotalSemesters { get; set; }
        public int IntakeCapacity { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }

    public sealed class UpsertProgramRequest
    {
        public long? ProgramId { get; set; }
        public long DepartmentId { get; set; }
        public string ProgramCode { get; set; } = string.Empty;
        public string ProgramName { get; set; } = string.Empty;
        public string DegreeLevel { get; set; } = "UG";
        public int DurationYears { get; set; } = 4;
        public int TotalSemesters { get; set; } = 8;
        public int IntakeCapacity { get; set; } = 60;
        public bool IsActive { get; set; } = true;
    }

    public sealed class CourseDto
    {
        public long CourseId { get; set; }
        public long DepartmentId { get; set; }
        public string DepartmentCode { get; set; } = string.Empty;
        public long? ProgramId { get; set; }
        public string? ProgramCode { get; set; }
        public string CourseCode { get; set; } = string.Empty;
        public string CourseTitle { get; set; } = string.Empty;
        public string CourseType { get; set; } = "Theory";
        public int SemesterNumber { get; set; }
        public decimal Credits { get; set; }
        public int MaxInternalMarks { get; set; }
        public int MaxExternalMarks { get; set; }
        public bool IsActive { get; set; }
    }

    public sealed class UpsertCourseRequest
    {
        public long? CourseId { get; set; }
        public long DepartmentId { get; set; }
        public long? ProgramId { get; set; }
        public string CourseCode { get; set; } = string.Empty;
        public string CourseTitle { get; set; } = string.Empty;
        public string CourseType { get; set; } = "Theory";
        public int SemesterNumber { get; set; } = 1;
        public decimal Credits { get; set; } = 4m;
        public int MaxInternalMarks { get; set; } = 40;
        public int MaxExternalMarks { get; set; } = 60;
        public bool IsActive { get; set; } = true;
    }

    public sealed class SectionDto
    {
        public long SectionId { get; set; }
        public long ProgramId { get; set; }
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

    public sealed class UpsertSectionRequest
    {
        public long? SectionId { get; set; }
        public long ProgramId { get; set; }
        public long AcademicYearId { get; set; }
        public int SemesterNumber { get; set; } = 1;
        public string SectionCode { get; set; } = string.Empty;
        public string? BatchLabel { get; set; }
        public int MaxStrength { get; set; } = 60;
        public bool IsActive { get; set; } = true;
    }

    public sealed class RegulationDto
    {
        public long RegulationId { get; set; }
        public long ProgramId { get; set; }
        public string ProgramCode { get; set; } = string.Empty;
        public string ProgramName { get; set; } = string.Empty;
        public string RegulationCode { get; set; } = string.Empty;
        public string RegulationName { get; set; } = string.Empty;
        public int EffectiveFromYear { get; set; }
        public decimal MinAttendancePercent { get; set; }
        public decimal CondonationMinPercent { get; set; }
        public decimal PassMinTotalPercent { get; set; }
        public bool IsActive { get; set; }
    }

    public sealed class UpsertRegulationRequest
    {
        public long? RegulationId { get; set; }
        public long ProgramId { get; set; }
        public string RegulationCode { get; set; } = string.Empty;
        public string RegulationName { get; set; } = string.Empty;
        public int EffectiveFromYear { get; set; }
        public decimal MinAttendancePercent { get; set; } = 75m;
        public decimal CondonationMinPercent { get; set; } = 65m;
        public decimal PassMinTotalPercent { get; set; } = 40m;
        public bool IsActive { get; set; } = true;
    }

    public sealed class GradingSchemeEntryDto
    {
        public long GradingSchemeEntryId { get; set; }
        public long RegulationId { get; set; }
        public string GradeLetter { get; set; } = string.Empty;
        public decimal GradePoint { get; set; }
        public decimal MinPercent { get; set; }
        public decimal MaxPercent { get; set; }
        public bool IsPassGrade { get; set; }
        public string? Description { get; set; }
    }

    public sealed class UpsertGradingSchemeEntryRequest
    {
        public long? GradingSchemeEntryId { get; set; }
        public long RegulationId { get; set; }
        public string GradeLetter { get; set; } = string.Empty;
        public decimal GradePoint { get; set; }
        public decimal MinPercent { get; set; }
        public decimal MaxPercent { get; set; }
        public bool IsPassGrade { get; set; } = true;
        public string? Description { get; set; }
    }

    public sealed class FeeHeadDto
    {
        public long FeeHeadId { get; set; }
        public string FeeHeadCode { get; set; } = string.Empty;
        public string FeeHeadName { get; set; } = string.Empty;
        public string Category { get; set; } = "Tuition";
        public bool IsRefundable { get; set; }
        public bool IsActive { get; set; }
    }

    public sealed class UpsertFeeHeadRequest
    {
        public long? FeeHeadId { get; set; }
        public string FeeHeadCode { get; set; } = string.Empty;
        public string FeeHeadName { get; set; } = string.Empty;
        public string Category { get; set; } = "Tuition";
        public bool IsRefundable { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public sealed class HolidayDto
    {
        public long HolidayId { get; set; }
        public long AcademicYearId { get; set; }
        public string YearCode { get; set; } = string.Empty;
        public DateTime HolidayDate { get; set; }
        public string HolidayName { get; set; } = string.Empty;
        public string HolidayType { get; set; } = "Institutional";
        public bool IsActive { get; set; }
    }

    public sealed class UpsertHolidayRequest
    {
        public long? HolidayId { get; set; }
        public long AcademicYearId { get; set; }
        public DateTime HolidayDate { get; set; }
        public string HolidayName { get; set; } = string.Empty;
        public string HolidayType { get; set; } = "Institutional";
        public bool IsActive { get; set; } = true;
    }

    public sealed class MasterBulkImportRowErrorDto
    {
        public int RowNumber { get; set; }
        public string Identifier { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }

    public sealed class MasterBulkImportResultDto
    {
        public string EntityType { get; set; } = string.Empty;
        public int TotalRows { get; set; }
        public int ImportedCount { get; set; }
        public int ErrorCount { get; set; }
        public List<MasterBulkImportRowErrorDto> Errors { get; set; } = new List<MasterBulkImportRowErrorDto>();
    }
}
