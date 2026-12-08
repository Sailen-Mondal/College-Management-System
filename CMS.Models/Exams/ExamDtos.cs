// Author: Anushka
// Date: 2026-12-03
// Purpose: Pure dependency-free DTOs and constants for Module 08 Examinations and Results (FR-EXM-01..08).

using System;
using System.Collections.Generic;

namespace CMS.Models.Exams
{
    public static class ExamConstants
    {
        public static readonly string[] SessionSlots = { "FN", "AN" };
        public static readonly string[] ModerationTypes = { "Moderation", "Revaluation", "Grace" };
    }

    public sealed class ExamTypeDto
    {
        public long ExamTypeId { get; set; }
        public string TypeCode { get; set; } = string.Empty;
        public string TypeName { get; set; } = string.Empty;
        public decimal WeightagePercent { get; set; }
        public decimal MaxMarks { get; set; }
        public decimal PassingPercent { get; set; }
        public bool IsActive { get; set; }
    }

    public sealed class UpsertExamTypeRequest
    {
        public long? ExamTypeId { get; set; }
        public string TypeCode { get; set; } = string.Empty;
        public string TypeName { get; set; } = string.Empty;
        public decimal WeightagePercent { get; set; }
        public decimal MaxMarks { get; set; } = 100.00m;
        public decimal PassingPercent { get; set; } = 40.00m;
    }

    public sealed class ExamCycleDto
    {
        public long ExamCycleId { get; set; }
        public string CycleCode { get; set; } = string.Empty;
        public string CycleName { get; set; } = string.Empty;
        public long AcademicYearId { get; set; }
        public string YearCode { get; set; } = string.Empty;
        public int SemesterNumber { get; set; }
        public long RegulationId { get; set; }
        public string RegulationCode { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public bool ResultsPublished { get; set; }
        public DateTime? PublishedAtUtc { get; set; }
        public bool IsActive { get; set; }
    }

    public sealed class UpsertExamCycleRequest
    {
        public long? ExamCycleId { get; set; }
        public string CycleCode { get; set; } = string.Empty;
        public string CycleName { get; set; } = string.Empty;
        public long AcademicYearId { get; set; }
        public int SemesterNumber { get; set; } = 1;
        public long RegulationId { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
    }

    public sealed class ExamDateSheetItemDto
    {
        public long DateSheetId { get; set; }
        public long ExamCycleId { get; set; }
        public string CycleCode { get; set; } = string.Empty;
        public long ExamTypeId { get; set; }
        public string TypeCode { get; set; } = string.Empty;
        public string TypeName { get; set; } = string.Empty;
        public long CourseId { get; set; }
        public string CourseCode { get; set; } = string.Empty;
        public string CourseTitle { get; set; } = string.Empty;
        public decimal Credits { get; set; }
        public DateTime ExamDate { get; set; }
        public string SessionSlot { get; set; } = "FN";
        public long RoomId { get; set; }
        public string RoomCode { get; set; } = string.Empty;
        public long InvigilatorFacultyId { get; set; }
        public string InvigilatorName { get; set; } = string.Empty;
    }

    public sealed class UpsertExamDateSheetRequest
    {
        public long? DateSheetId { get; set; }
        public long ExamCycleId { get; set; }
        public long ExamTypeId { get; set; }
        public long CourseId { get; set; }
        public DateTime ExamDate { get; set; }
        public string SessionSlot { get; set; } = "FN";
        public long RoomId { get; set; }
        public long InvigilatorFacultyId { get; set; }
    }

    public sealed class UpsertDateSheetResultDto
    {
        public int ResultCode { get; set; }
        public string ResultMessage { get; set; } = string.Empty;
        public long? DateSheetId { get; set; }
    }

    public sealed class HallTicketDto
    {
        public long HallTicketId { get; set; }
        public long ExamCycleId { get; set; }
        public string CycleCode { get; set; } = string.Empty;
        public string CycleName { get; set; } = string.Empty;
        public long StudentId { get; set; }
        public string EnrolmentNo { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string HallTicketNo { get; set; } = string.Empty;
        public decimal AttendancePercent { get; set; }
        public string AttendanceStatus { get; set; } = string.Empty;
        public bool IsFeeCleared { get; set; }
        public bool IsPrincipalOverride { get; set; }
        public string? OverrideReason { get; set; }
        public string EligibilityStatus { get; set; } = "Issued";
        public DateTime IssuedAtUtc { get; set; }
    }

    public sealed class EvaluateHallTicketRequest
    {
        public long ExamCycleId { get; set; }
        public long StudentId { get; set; }
        public bool IsPrincipalOverride { get; set; }
        public string? OverrideReason { get; set; }
    }

    public sealed class ExamMarkDto
    {
        public long MarkId { get; set; }
        public long ExamCycleId { get; set; }
        public long ExamTypeId { get; set; }
        public string TypeCode { get; set; } = string.Empty;
        public decimal WeightagePercent { get; set; }
        public long CourseId { get; set; }
        public string CourseCode { get; set; } = string.Empty;
        public string CourseTitle { get; set; } = string.Empty;
        public decimal Credits { get; set; }
        public long StudentId { get; set; }
        public string EnrolmentNo { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public decimal MaxMarks { get; set; }
        public decimal MarksObtained { get; set; }
        public bool IsAbsent { get; set; }
        public bool IsUfmHold { get; set; }
        public bool IsLocked { get; set; }
        public long? SubmittedByFacultyId { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }

    public sealed class SaveExamMarkRequest
    {
        public long ExamCycleId { get; set; }
        public long ExamTypeId { get; set; }
        public long CourseId { get; set; }
        public long StudentId { get; set; }
        public string EnrolmentNo { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public decimal MarksObtained { get; set; }
        public bool IsAbsent { get; set; }
        public bool IsUfmHold { get; set; }
    }

    public sealed class LockExamMarksRequest
    {
        public long ExamCycleId { get; set; }
        public long ExamTypeId { get; set; }
        public long CourseId { get; set; }
    }

    public sealed class ModerateMarkRequest
    {
        public decimal RevisedMarks { get; set; }
        public string ModerationType { get; set; } = "Moderation";
        public string Reason { get; set; } = string.Empty;
    }

    public sealed class StudentCourseResultDto
    {
        public long CourseResultId { get; set; }
        public long ExamCycleId { get; set; }
        public long StudentId { get; set; }
        public long CourseId { get; set; }
        public string CourseCode { get; set; } = string.Empty;
        public string CourseTitle { get; set; } = string.Empty;
        public decimal Credits { get; set; }
        public decimal TotalWeightedMarks { get; set; }
        public string GradeLetter { get; set; } = string.Empty;
        public decimal GradePoint { get; set; }
        public bool IsPass { get; set; }
        public bool IsBacklog { get; set; }
        public bool IsUfmHold { get; set; }
    }

    public sealed class StudentSemesterResultDto
    {
        public long SemesterResultId { get; set; }
        public long ExamCycleId { get; set; }
        public string CycleCode { get; set; } = string.Empty;
        public string CycleName { get; set; } = string.Empty;
        public long AcademicYearId { get; set; }
        public int SemesterNumber { get; set; }
        public long StudentId { get; set; }
        public string EnrolmentNo { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public decimal TotalCreditsRegistered { get; set; }
        public decimal TotalCreditsEarned { get; set; }
        public decimal Sgpa { get; set; }
        public decimal Cgpa { get; set; }
        public int BacklogCount { get; set; }
        public string ResultStatus { get; set; } = "Pass";
        public bool IsPublished { get; set; }
        public DateTime? PublishedAtUtc { get; set; }
    }

    public sealed class SubjectPerformanceItemDto
    {
        public long CourseId { get; set; }
        public string CourseCode { get; set; } = string.Empty;
        public string CourseTitle { get; set; } = string.Empty;
        public int AppearedCount { get; set; }
        public int PassedCount { get; set; }
        public int BacklogCount { get; set; }
        public decimal PassPercent { get; set; }
        public decimal AverageWeightedMarks { get; set; }
        public decimal HighestWeightedMarks { get; set; }
    }

    public sealed class ExamAnalyticsDto
    {
        public long ExamCycleId { get; set; }
        public int TotalStudents { get; set; }
        public int PassedStudents { get; set; }
        public int BacklogStudents { get; set; }
        public int WithheldStudents { get; set; }
        public decimal PassPercent { get; set; }
        public decimal HighestSgpa { get; set; }
        public string? TopperName { get; set; }
        public string? TopperEnrolmentNo { get; set; }
        public List<SubjectPerformanceItemDto> SubjectAnalytics { get; set; } = new List<SubjectPerformanceItemDto>();
    }
}
