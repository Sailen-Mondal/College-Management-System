// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: Audit trail search and display DTOs shared across CMS.DataAccess, CMS.Business, CMS.Api, and CMS.Web.

using System;
using CMS.Models.Common;

namespace CMS.Models.Audit
{
    public class AuditLogEntryDto
    {
        public long AuditLogId { get; set; }

        public string ModuleCode { get; set; } = string.Empty;

        public string EntityName { get; set; } = string.Empty;

        public string EntityId { get; set; } = string.Empty;

        public string Action { get; set; } = string.Empty;

        public long? UserId { get; set; }

        public string? UserName { get; set; }

        public string? UserRole { get; set; }

        public string? OldValuesJson { get; set; }

        public string? NewValuesJson { get; set; }

        public string? IpAddress { get; set; }

        public string? CorrelationId { get; set; }

        public bool IsPiiScrubbed { get; set; }

        public DateTimeOffset CreatedAtUtc { get; set; }
    }

    public class AuditLogSearchRequestDto : PagedRequest
    {
        public string? ModuleCode { get; set; }

        public string? EntityName { get; set; }

        public string? EntityId { get; set; }

        public string? Action { get; set; }

        public long? UserId { get; set; }

        public DateTimeOffset? FromUtc { get; set; }

        public DateTimeOffset? ToUtc { get; set; }

        public string? CorrelationId { get; set; }
    }
}
