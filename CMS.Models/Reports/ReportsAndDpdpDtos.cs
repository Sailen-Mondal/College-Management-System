// Author: Anushka
// Date: 2026-12-03
// Purpose: Pure dependency-free DTOs for Module 14 MIS KPI Dashboards, NAAC Regulatory Reports, and DPDP Compliance (FR-RPT-01..03, NFR-05).

using System;
using System.Collections.Generic;

namespace CMS.Models.Reports
{
    public sealed class ExecutiveKpiSummaryDto
    {
        public int ActiveStudents { get; set; }
        public int TotalApplications { get; set; }
        public int AdmittedApplications { get; set; }
        public int ActiveFaculty { get; set; }
        public decimal TotalFeeCollectedInr { get; set; }
        public decimal TotalFeeOutstandingInr { get; set; }
        public int ActiveLibraryLoans { get; set; }
        public int ActiveHostelResidents { get; set; }
        public int PublishedResultsCount { get; set; }
    }

    public sealed class NaacProgramProfileDto
    {
        public string ProgramCode { get; set; } = string.Empty;
        public string ProgramName { get; set; } = string.Empty;
        public string DegreeLevel { get; set; } = string.Empty;
        public string DepartmentCode { get; set; } = string.Empty;
        public int EnrolledStudents { get; set; }
        public int DepartmentFaculty { get; set; }
        public int AdmissionsConverted { get; set; }
    }

    public sealed class DpdpConsentRecordDto
    {
        public long ConsentId { get; set; }
        public long? StudentId { get; set; }
        public string SubjectName { get; set; } = string.Empty;
        public string ConsentScope { get; set; } = string.Empty;
        public bool IsGranted { get; set; }
        public bool IsAdultSelfConsent { get; set; }
        public string? GuardianName { get; set; }
        public DateTime RecordedAtUtc { get; set; }
    }

    public sealed class RecordDpdpConsentRequest
    {
        public long? StudentId { get; set; }
        public string SubjectName { get; set; } = string.Empty;
        public string ConsentScope { get; set; } = "AcademicAndExamProcessing";
        public bool IsGranted { get; set; } = true;
        public bool IsAdultSelfConsent { get; set; } = true;
        public string? GuardianName { get; set; }
    }

    public sealed class DpdpErasureRequestDto
    {
        public long ErasureRequestId { get; set; }
        public long StudentId { get; set; }
        public string EnrolmentNo { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public string Status { get; set; } = "Completed";
        public long? ProcessedByUserId { get; set; }
        public DateTime? ProcessedAtUtc { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }

    public sealed class ExecuteDpdpErasureRequest
    {
        public long StudentId { get; set; }
        public string Reason { get; set; } = "DPDP Act Right to Erasure Request";
    }
}
