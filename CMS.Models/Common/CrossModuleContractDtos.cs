// Author: Anushka
// Date: 2026-12-03
// Purpose: Pure dependency-free DTOs shared across module boundaries (adm -> sis, exam -> fee, lib/ht -> fee).

using System;

namespace CMS.Models.Common
{
    public sealed class StudentEnrolmentContractRequest
    {
        public long ApplicationId { get; set; }
        public string ApplicationNo { get; set; } = string.Empty;
        public long AcademicYearId { get; set; }
        public long ProgramId { get; set; }
        public long? SectionId { get; set; }
        public int SemesterNumber { get; set; } = 1;
        public string FullName { get; set; } = string.Empty;
        public DateTime DateOfBirth { get; set; }
        public string Gender { get; set; } = "Male";
        public string AdmissionCategory { get; set; } = "General";
        public string Email { get; set; } = string.Empty;
        public string Mobile { get; set; } = string.Empty;
        public string? GuardianName { get; set; }
        public string? GuardianMobile { get; set; }
        public string? AddressLine { get; set; }
        public string? City { get; set; }
        public string? State { get; set; }
    }

    public sealed class StudentEnrolmentContractResult
    {
        public long StudentId { get; set; }
        public string EnrolmentNo { get; set; } = string.Empty;
        public bool CreatedNew { get; set; }
    }

    public sealed class FeeDuesEligibilityResult
    {
        public long StudentId { get; set; }
        public bool IsCleared { get; set; }
        public decimal OutstandingAmountInr { get; set; }
        public bool HasUnclearedCheque { get; set; }
        public string Reason { get; set; } = "Clear";
    }

    public sealed class ServiceFeeDemandRequest
    {
        public long StudentId { get; set; }
        public long AcademicYearId { get; set; }
        public int SemesterNumber { get; set; } = 1;
        public string SourceModule { get; set; } = string.Empty;
        public long SourceRecordId { get; set; }
        public string FeeHeadCode { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal AmountInr { get; set; }
        public DateTime DueDate { get; set; }
    }

    public sealed class ServiceFeeDemandResult
    {
        public long DemandId { get; set; }
        public string DemandNo { get; set; } = string.Empty;
    }
}
