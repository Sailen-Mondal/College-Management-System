// Author: Anushka
// Date: 2026-12-03
// Purpose: Pure dependency-free DTOs and request contracts for Targeted Notices and Academic Events Calendar (FR-COM-01, FR-COM-03).

using System;
using System.Collections.Generic;

namespace CMS.Models.Communication
{
    public sealed class NoticeTargetDto
    {
        public long NoticeTargetId { get; set; }
        public long NoticeId { get; set; }
        public string? TargetRoleCode { get; set; }
        public long? DepartmentId { get; set; }
        public string? DepartmentCode { get; set; }
        public long? ProgramId { get; set; }
        public string? ProgramCode { get; set; }
        public string? BatchLabel { get; set; }
    }

    public sealed class NoticeTargetInput
    {
        public string? TargetRoleCode { get; set; }
        public long? DepartmentId { get; set; }
        public long? ProgramId { get; set; }
        public string? BatchLabel { get; set; }
    }

    public sealed class NoticeDto
    {
        public long NoticeId { get; set; }
        public string NoticeNumber { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Category { get; set; } = NoticeCategories.General;
        public string Priority { get; set; } = NoticePriorities.Normal;
        public string? Summary { get; set; }
        public string Body { get; set; } = string.Empty;
        public bool IsPinned { get; set; }
        public string Status { get; set; } = NoticeStatuses.Draft;
        public long? AcademicYearId { get; set; }
        public string? AcademicYearCode { get; set; }
        public DateTime? PublishedAtUtc { get; set; }
        public DateTime? ExpiresAtUtc { get; set; }
        public long? CreatedByUserId { get; set; }
        public string? CreatedByName { get; set; }
        public long? PublishedByUserId { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
        public List<NoticeTargetDto> Targets { get; set; } = new List<NoticeTargetDto>();
    }

    public sealed class UpsertNoticeRequest
    {
        public long? NoticeId { get; set; }
        public string? NoticeNumber { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Category { get; set; } = NoticeCategories.General;
        public string Priority { get; set; } = NoticePriorities.Normal;
        public string? Summary { get; set; }
        public string Body { get; set; } = string.Empty;
        public bool IsPinned { get; set; }
        public string Status { get; set; } = NoticeStatuses.Draft;
        public long? AcademicYearId { get; set; }
        public DateTime? ExpiresAtUtc { get; set; }
        public List<NoticeTargetInput> Targets { get; set; } = new List<NoticeTargetInput>();
        public bool DispatchEmailOutbox { get; set; }
        public bool DispatchInAppNotification { get; set; }
        public List<string> EmailRecipients { get; set; } = new List<string>();
    }

    public sealed class UpdateNoticeStatusRequest
    {
        public string NewStatus { get; set; } = NoticeStatuses.Published;
        public bool? IsPinned { get; set; }
        public bool DispatchEmailOutbox { get; set; }
        public bool DispatchInAppNotification { get; set; }
        public List<string> EmailRecipients { get; set; } = new List<string>();
    }

    public sealed class NoticeRecipientDto
    {
        public long UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
    }

    public sealed class AcademicEventDto
    {
        public long AcademicEventId { get; set; }
        public long? AcademicYearId { get; set; }
        public string? AcademicYearCode { get; set; }
        public long? DepartmentId { get; set; }
        public string? DepartmentCode { get; set; }
        public string? DepartmentName { get; set; }
        public string Title { get; set; } = string.Empty;
        public string EventType { get; set; } = AcademicEventTypes.Academic;
        public string? Description { get; set; }
        public string? Venue { get; set; }
        public DateTime StartDateTimeUtc { get; set; }
        public DateTime EndDateTimeUtc { get; set; }
        public bool IsAllDay { get; set; }
        public string? AudienceRoleCode { get; set; }
        public string Status { get; set; } = AcademicEventStatuses.Scheduled;
        public long? CreatedByUserId { get; set; }
        public string? CreatedByName { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }

    public sealed class UpsertAcademicEventRequest
    {
        public long? AcademicEventId { get; set; }
        public long? AcademicYearId { get; set; }
        public long? DepartmentId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string EventType { get; set; } = AcademicEventTypes.Academic;
        public string? Description { get; set; }
        public string? Venue { get; set; }
        public DateTime StartDateTimeUtc { get; set; } = DateTime.UtcNow.Date;
        public DateTime EndDateTimeUtc { get; set; } = DateTime.UtcNow.Date.AddHours(2);
        public bool IsAllDay { get; set; }
        public string? AudienceRoleCode { get; set; }
        public string Status { get; set; } = AcademicEventStatuses.Scheduled;
    }

    public sealed class UpdateAcademicEventStatusRequest
    {
        public string NewStatus { get; set; } = AcademicEventStatuses.Scheduled;
    }
}
