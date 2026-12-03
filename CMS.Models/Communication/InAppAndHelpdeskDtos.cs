// Author: Anushka
// Date: 2026-12-03
// Purpose: Pure dependency-free DTOs and request contracts for In-App Notification Bell and Helpdesk Tickets (FR-COM-02, FR-COM-04).

using System;
using System.Collections.Generic;

namespace CMS.Models.Communication
{
    public sealed class InAppNotificationDto
    {
        public long InAppNotificationId { get; set; }
        public long UserId { get; set; }
        public long? OutboxJobId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Category { get; set; } = InAppNotificationCategories.System;
        public string? LinkUrl { get; set; }
        public bool IsRead { get; set; }
        public DateTime? ReadAtUtc { get; set; }
        public string? CorrelationId { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }

    public sealed class UnreadNotificationCountDto
    {
        public int UnreadCount { get; set; }
    }

    public sealed class CreateInAppNotificationRequest
    {
        public long? UserId { get; set; }
        public string? TargetRoleCode { get; set; }
        public long? DepartmentId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Category { get; set; } = InAppNotificationCategories.Notice;
        public string? LinkUrl { get; set; }
    }

    public sealed class HelpdeskTicketDto
    {
        public long TicketId { get; set; }
        public string TicketNumber { get; set; } = string.Empty;
        public long RaisedByUserId { get; set; }
        public string RaisedByName { get; set; } = string.Empty;
        public string RaisedByRole { get; set; } = string.Empty;
        public long? DepartmentId { get; set; }
        public string? DepartmentCode { get; set; }
        public string? DepartmentName { get; set; }
        public string Category { get; set; } = HelpdeskCategories.General;
        public string Priority { get; set; } = HelpdeskPriorities.Medium;
        public string Subject { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Status { get; set; } = HelpdeskStatuses.Open;
        public long? AssignedToUserId { get; set; }
        public string? AssignedToName { get; set; }
        public string? ResolutionNotes { get; set; }
        public DateTime? ResolvedAtUtc { get; set; }
        public DateTime? ClosedAtUtc { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
        public int CommentCount { get; set; }
    }

    public sealed class HelpdeskTicketCommentDto
    {
        public long CommentId { get; set; }
        public long TicketId { get; set; }
        public long AuthorUserId { get; set; }
        public string AuthorName { get; set; } = string.Empty;
        public string AuthorRole { get; set; } = string.Empty;
        public string CommentText { get; set; } = string.Empty;
        public bool IsInternalNote { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }

    public sealed class HelpdeskTicketDetailDto
    {
        public HelpdeskTicketDto Ticket { get; set; } = new HelpdeskTicketDto();
        public List<HelpdeskTicketCommentDto> Comments { get; set; } = new List<HelpdeskTicketCommentDto>();
    }

    public sealed class CreateHelpdeskTicketRequest
    {
        public long? DepartmentId { get; set; }
        public string Category { get; set; } = HelpdeskCategories.General;
        public string Priority { get; set; } = HelpdeskPriorities.Medium;
        public string Subject { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }

    public sealed class AddHelpdeskCommentRequest
    {
        public string CommentText { get; set; } = string.Empty;
        public bool IsInternalNote { get; set; }
    }

    public sealed class UpdateHelpdeskTicketStatusRequest
    {
        public string NewStatus { get; set; } = HelpdeskStatuses.InProgress;
        public long? AssignedToUserId { get; set; }
        public string? AssignedToName { get; set; }
        public string? ResolutionNotes { get; set; }
    }
}
