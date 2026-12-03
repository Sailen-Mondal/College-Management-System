// Author: Anushka
// Date: 2026-12-03
// Purpose: Pure dependency-free DTOs and constants for Module 04 Student Information System (FR-STU-01..06).

using System;
using System.Collections.Generic;
using CMS.Models.Attendance;
using CMS.Models.Common;
using CMS.Models.HostelTransport;
using CMS.Models.Library;

namespace CMS.Models.Students
{
    public static class StudentConstants
    {
        public static readonly string[] LifecycleStatuses = { "Active", "Detained", "Transferred", "Dropped", "PassedOut" };
        public static readonly string[] PromotionDecisions = { "Promoted", "Detained", "PassedOut" };
        public static readonly string[] CertificateTypes = { "IDCard", "Bonafide", "Transfer", "Character" };
    }

    public sealed class StudentProfileDto
    {
        public long StudentId { get; set; }
        public string EnrolmentNo { get; set; } = string.Empty;
        public string? RollNo { get; set; }
        public string? ApaarAbcId { get; set; }
        public long? UserId { get; set; }
        public long AcademicYearId { get; set; }
        public string YearCode { get; set; } = string.Empty;
        public long ProgramId { get; set; }
        public string ProgramCode { get; set; } = string.Empty;
        public string ProgramName { get; set; } = string.Empty;
        public long? SectionId { get; set; }
        public string? SectionCode { get; set; }
        public int CurrentSemester { get; set; }
        public string FullName { get; set; } = string.Empty;
        public DateTime DateOfBirth { get; set; }
        public string Gender { get; set; } = "Male";
        public string AdmissionCategory { get; set; } = "General";
        public string Email { get; set; } = string.Empty;
        public string Mobile { get; set; } = string.Empty;
        public string? GuardianName { get; set; }
        public string? GuardianMobile { get; set; }
        public string? MaskedAadhaar { get; set; }
        public string? City { get; set; }
        public string? State { get; set; }
        public string Status { get; set; } = "Active";
        public long? SourceApplicationId { get; set; }
        public bool IsActive { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }

    public sealed class UpsertStudentRequest
    {
        public long? StudentId { get; set; }
        public string EnrolmentNo { get; set; } = string.Empty;
        public string? RollNo { get; set; }
        public string? ApaarAbcId { get; set; }
        public long? UserId { get; set; }
        public long AcademicYearId { get; set; }
        public long ProgramId { get; set; }
        public long? SectionId { get; set; }
        public int CurrentSemester { get; set; } = 1;
        public string FullName { get; set; } = string.Empty;
        public DateTime DateOfBirth { get; set; } = new DateTime(2007, 1, 1);
        public string Gender { get; set; } = "Male";
        public string AdmissionCategory { get; set; } = "General";
        public string Email { get; set; } = string.Empty;
        public string Mobile { get; set; } = string.Empty;
        public string? GuardianName { get; set; }
        public string? GuardianMobile { get; set; }
        public string? AadhaarNumber { get; set; }
        public string? AddressLine { get; set; }
        public string? City { get; set; }
        public string? State { get; set; }
        public string Status { get; set; } = "Active";
    }

    public sealed class BulkPromoteStudentsRequest
    {
        public long AcademicYearId { get; set; }
        public long ProgramId { get; set; }
        public int FromSemester { get; set; } = 1;
        public int ToSemester { get; set; } = 2;
        public string Decision { get; set; } = "Promoted";
        public long? SectionId { get; set; }
        public string? Remarks { get; set; }
    }

    public sealed class UpdateStudentStatusRequest
    {
        public string Status { get; set; } = "Active";
    }

    public sealed class CertificateRecordDto
    {
        public long CertificateId { get; set; }
        public long StudentId { get; set; }
        public string EnrolmentNo { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string CertificateType { get; set; } = "Bonafide";
        public string CertificateNo { get; set; } = string.Empty;
        public string? Purpose { get; set; }
        public string Status { get; set; } = "Issued";
        public long? IssuedByUserId { get; set; }
        public DateTime IssuedAtUtc { get; set; }
    }

    public sealed class IssueCertificateRequest
    {
        public long StudentId { get; set; }
        public string CertificateType { get; set; } = "Bonafide";
        public string? Purpose { get; set; }
    }

    public sealed class ParentWardDto
    {
        public long ParentMapId { get; set; }
        public long ParentUserId { get; set; }
        public long StudentId { get; set; }
        public string EnrolmentNo { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string ProgramCode { get; set; } = string.Empty;
        public int CurrentSemester { get; set; }
        public string Relationship { get; set; } = "Guardian";
        public bool IsPrimary { get; set; }
    }

    public sealed class LinkParentWardRequest
    {
        public long ParentUserId { get; set; }
        public long StudentId { get; set; }
        public string Relationship { get; set; } = "Guardian";
        public bool IsPrimary { get; set; } = true;
    }

    public sealed class Student360Dto
    {
        public StudentProfileDto Student { get; set; } = new StudentProfileDto();
        public List<ExamAttendanceEligibilityDto> AttendanceSummary { get; set; } = new List<ExamAttendanceEligibilityDto>();
        public FeeDuesEligibilityResult? FeeEligibility { get; set; }
        public List<BookLoanDto> LibraryLoans { get; set; } = new List<BookLoanDto>();
        public List<LibraryFineDto> LibraryFines { get; set; } = new List<LibraryFineDto>();
        public List<HostelAllocationDto> HostelAllocations { get; set; } = new List<HostelAllocationDto>();
        public List<TransportAllocationDto> TransportAllocations { get; set; } = new List<TransportAllocationDto>();
        public List<CertificateRecordDto> Certificates { get; set; } = new List<CertificateRecordDto>();
    }
}
