// Author: Anushka
// Date: 2026-12-02
// Purpose: Pure dependency-free DTOs and constants for Module 12 Communication and Outbox (FR-COM-02).

using System;
using System.Collections.Generic;

namespace CMS.Models.Communication
{
    public static class NotificationChannels
    {
        public const string Email = "EMAIL";
        public const string Sms = "SMS";
        public const string InApp = "INAPP";

        public static readonly string[] All = { Email, Sms, InApp };
    }

    public static class OutboxJobStatuses
    {
        public const string Pending = "Pending";
        public const string Processing = "Processing";
        public const string Completed = "Completed";
        public const string Failed = "Failed";
        public const string DeadLetter = "DeadLetter";

        public static readonly string[] All = { Pending, Processing, Completed, Failed, DeadLetter };
    }

    public sealed class NotificationTemplateDto
    {
        public long TemplateId { get; set; }
        public string TemplateCode { get; set; } = string.Empty;
        public string TemplateName { get; set; } = string.Empty;
        public string Channel { get; set; } = NotificationChannels.Email;
        public string? SubjectTemplate { get; set; }
        public string BodyTemplate { get; set; } = string.Empty;
        public string? DltTemplateId { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }

    public sealed class UpsertNotificationTemplateRequest
    {
        public long? TemplateId { get; set; }
        public string TemplateCode { get; set; } = string.Empty;
        public string TemplateName { get; set; } = string.Empty;
        public string Channel { get; set; } = NotificationChannels.Email;
        public string? SubjectTemplate { get; set; }
        public string BodyTemplate { get; set; } = string.Empty;
        public string? DltTemplateId { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public sealed class OutboxJobSummaryDto
    {
        public long OutboxJobId { get; set; }
        public string JobType { get; set; } = string.Empty;
        public string Channel { get; set; } = NotificationChannels.Email;
        public string Recipient { get; set; } = string.Empty;
        public string? Subject { get; set; }
        public string PayloadJson { get; set; } = "{}";
        public string Status { get; set; } = OutboxJobStatuses.Pending;
        public int AttemptCount { get; set; }
        public int MaxAttempts { get; set; }
        public DateTime NextAttemptUtc { get; set; }
        public string? LastError { get; set; }
        public string? CorrelationId { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? ProcessedAtUtc { get; set; }
    }

    public sealed class EnqueueTemplatedNotificationRequest
    {
        public string TemplateCode { get; set; } = string.Empty;
        public string Recipient { get; set; } = string.Empty;
        public Dictionary<string, string> Tokens { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public string? CorrelationId { get; set; }
        public DateTime? ScheduledAtUtc { get; set; }
    }

    public sealed class EnqueueRawNotificationRequest
    {
        public string JobType { get; set; } = string.Empty;
        public string Channel { get; set; } = NotificationChannels.Email;
        public string Recipient { get; set; } = string.Empty;
        public string? Subject { get; set; }
        public string Body { get; set; } = string.Empty;
        public string? DltTemplateId { get; set; }
        public string? CorrelationId { get; set; }
        public DateTime? ScheduledAtUtc { get; set; }
    }

    public sealed class SmsSandboxMessageDto
    {
        public long SmsSandboxMessageId { get; set; }
        public long? OutboxJobId { get; set; }
        public string RecipientMobile { get; set; } = string.Empty;
        public string MessageText { get; set; } = string.Empty;
        public string JobType { get; set; } = string.Empty;
        public string? DltTemplateId { get; set; }
        public string? CorrelationId { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }

    public sealed class OutboxDrainResultDto
    {
        public int ClaimedCount { get; set; }
        public int SucceededCount { get; set; }
        public int FailedCount { get; set; }
        public string WorkerId { get; set; } = string.Empty;
    }
}
