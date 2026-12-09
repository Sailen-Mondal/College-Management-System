// Author: Anushka
// Date: 2026-12-03
// Purpose: Pure dependency-free DTOs and constants for Module 03 Admissions (FR-ADM-01..08).

using System;
using System.Collections.Generic;

namespace CMS.Models.Admissions
{
    public static class AdmissionsConstants
    {
        public static readonly string[] Categories = { "General", "OBC-NCL", "SC", "ST", "EWS" };
        public static readonly string[] ScrutinyStages = { "Submitted", "Verified", "Shortlisted", "Admitted", "Rejected", "Withdrawn" };
        public static readonly string[] DocumentTypes = { "Photo", "Marksheet12th", "IdProof", "CategoryCert" };
    }

    public sealed class AdmissionCycleDto
    {
        public long CycleId { get; set; }
        public long AcademicYearId { get; set; }
        public string YearCode { get; set; } = string.Empty;
        public long ProgramId { get; set; }
        public string ProgramCode { get; set; } = string.Empty;
        public string ProgramName { get; set; } = string.Empty;
        public string CycleCode { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public DateTime OpenDate { get; set; }
        public DateTime CloseDate { get; set; }
        public decimal ApplicationFeeInr { get; set; }
        public int TotalIntake { get; set; }
        public int GeneralSeats { get; set; }
        public int ObcNclSeats { get; set; }
        public int ScSeats { get; set; }
        public int StSeats { get; set; }
        public int EwsSeats { get; set; }
        public bool IsActive { get; set; }
    }

    public sealed class UpsertAdmissionCycleRequest
    {
        public long? CycleId { get; set; }
        public long AcademicYearId { get; set; }
        public long ProgramId { get; set; }
        public string CycleCode { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public DateTime OpenDate { get; set; }
        public DateTime CloseDate { get; set; }
        public decimal ApplicationFeeInr { get; set; } = 500.00m;
        public int TotalIntake { get; set; } = 60;
        public int GeneralSeats { get; set; } = 30;
        public int ObcNclSeats { get; set; } = 16;
        public int ScSeats { get; set; } = 9;
        public int StSeats { get; set; } = 5;
        public int EwsSeats { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public sealed class AdmissionApplicationDto
    {
        public long ApplicationId { get; set; }
        public string ApplicationNo { get; set; } = string.Empty;
        public long CycleId { get; set; }
        public string CycleCode { get; set; } = string.Empty;
        public long ProgramId { get; set; }
        public string ProgramCode { get; set; } = string.Empty;
        public string ProgramName { get; set; } = string.Empty;
        public long AcademicYearId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public DateTime DateOfBirth { get; set; }
        public string Gender { get; set; } = "Male";
        public string Category { get; set; } = "General";
        public bool IsPwD { get; set; }
        public string Email { get; set; } = string.Empty;
        public string Mobile { get; set; } = string.Empty;
        public string? GuardianName { get; set; }
        public string? GuardianMobile { get; set; }
        public string? AddressLine { get; set; }
        public string? City { get; set; }
        public string? State { get; set; }
        public decimal TwelfthPercent { get; set; }
        public decimal EntranceScore { get; set; }
        public decimal MeritIndexScore { get; set; }
        public string PaymentStatus { get; set; } = "Pending";
        public string? PaymentReference { get; set; }
        public DateTime? FeePaidAtUtc { get; set; }
        public string ScrutinyStatus { get; set; } = "Submitted";
        public string? AllocatedCategory { get; set; }
        public int? MeritRank { get; set; }
        public long? EnrolledStudentId { get; set; }
        public string? EnrolmentNo { get; set; }
        public string? RejectionReason { get; set; }
        public DateTime SubmittedAtUtc { get; set; }
    }

    public sealed class SubmitApplicationRequest
    {
        public long CycleId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public DateTime DateOfBirth { get; set; } = new DateTime(2008, 1, 1);
        public string Gender { get; set; } = "Male";
        public string Category { get; set; } = "General";
        public bool IsPwD { get; set; }
        public string Email { get; set; } = string.Empty;
        public string Mobile { get; set; } = string.Empty;
        public string? GuardianName { get; set; }
        public string? GuardianMobile { get; set; }
        public string? AddressLine { get; set; }
        public string? City { get; set; }
        public string? State { get; set; }
        public decimal TwelfthPercent { get; set; }
        public decimal EntranceScore { get; set; }
    }

    public sealed class SubmitApplicationResultDto
    {
        public int ResultCode { get; set; }
        public string ResultMessage { get; set; } = string.Empty;
        public long? ApplicationId { get; set; }
        public string? ApplicationNo { get; set; }
    }

    public sealed class RecordApplicationPaymentRequest
    {
        public string PaymentReference { get; set; } = string.Empty;
        public string? ApplicationNo { get; set; }
        public string? Mobile { get; set; }
    }

    public sealed class TransitionScrutinyStageRequest
    {
        public string ToStatus { get; set; } = "Verified";
        public string? Remarks { get; set; }
    }

    public sealed class MeritGenerationResultDto
    {
        public long CycleId { get; set; }
        public int EvaluatedCount { get; set; }
        public int ShortlistedCount { get; set; }
    }

    public sealed class AdmissionAnalyticsItemDto
    {
        public long CycleId { get; set; }
        public string CycleCode { get; set; } = string.Empty;
        public string ProgramCode { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public int TotalApplications { get; set; }
        public int PaidCount { get; set; }
        public int VerifiedCount { get; set; }
        public int ShortlistedCount { get; set; }
        public int AdmittedCount { get; set; }
        public int RejectedCount { get; set; }
    }
}
