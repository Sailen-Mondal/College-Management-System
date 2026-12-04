// Author: Anushka
// Date: 2026-12-03
// Purpose: Pure dependency-free DTOs for Module 13 Student and Parent Portal (FR-POR-01..04).

using System;
using System.Collections.Generic;
using CMS.Models.Attendance;
using CMS.Models.Communication;
using CMS.Models.Exams;
using CMS.Models.Fees;
using CMS.Models.Library;
using CMS.Models.Students;
using CMS.Models.Timetable;

namespace CMS.Models.Portal
{
    public sealed class ProfileUpdateRequestDto
    {
        public long RequestId { get; set; }
        public long StudentId { get; set; }
        public string EnrolmentNo { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public long RequestedByUserId { get; set; }
        public string? RequestedMobile { get; set; }
        public string? RequestedEmail { get; set; }
        public string? RequestedAddress { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending";
        public long? ReviewedByUserId { get; set; }
        public string? ReviewerRemarks { get; set; }
        public DateTime? ReviewedAtUtc { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }

    public sealed class SubmitProfileUpdateRequest
    {
        public long? StudentId { get; set; }
        public string? RequestedMobile { get; set; }
        public string? RequestedEmail { get; set; }
        public string? RequestedAddress { get; set; }
        public string Reason { get; set; } = string.Empty;
    }

    public sealed class ReviewProfileUpdateRequest
    {
        public string Status { get; set; } = "Approved";
        public string? ReviewerRemarks { get; set; }
    }

    public sealed class StudentPortalDashboardDto
    {
        public StudentProfileDto Student { get; set; } = new StudentProfileDto();
        public List<ParentWardDto> LinkedWards { get; set; } = new List<ParentWardDto>();
        public List<TimetableEntryDto> TodayTimetable { get; set; } = new List<TimetableEntryDto>();
        public List<ExamAttendanceEligibilityDto> AttendanceSummary { get; set; } = new List<ExamAttendanceEligibilityDto>();
        public List<StudentSemesterResultDto> PublishedResults { get; set; } = new List<StudentSemesterResultDto>();
        public List<StudentFeeDemandDto> FeeDemands { get; set; } = new List<StudentFeeDemandDto>();
        public List<FeePaymentDto> FeePayments { get; set; } = new List<FeePaymentDto>();
        public List<HallTicketDto> HallTickets { get; set; } = new List<HallTicketDto>();
        public List<BookLoanDto> ActiveLibraryLoans { get; set; } = new List<BookLoanDto>();
        public List<NoticeDto> RecentNotices { get; set; } = new List<NoticeDto>();
        public List<ProfileUpdateRequestDto> ProfileUpdateRequests { get; set; } = new List<ProfileUpdateRequestDto>();
    }
}
