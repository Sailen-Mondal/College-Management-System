// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Audit log service contract for recording statutory create/update/delete diffs (FR-RPT-04, NFR-10).

namespace CMS.Business.Common
{
    public sealed class AuditLogWriteRequest
    {
        public long? UserId { get; set; }

        public string Action { get; set; } = string.Empty;

        public string EntityName { get; set; } = string.Empty;

        public string EntityId { get; set; } = string.Empty;

        public string? OldValuesJson { get; set; }

        public string? NewValuesJson { get; set; }

        public string? IpAddress { get; set; }

        public string? CorrelationId { get; set; }
    }

    public interface IAuditService
    {
        Task WriteAsync(AuditLogWriteRequest entry, CancellationToken cancellationToken = default);
    }
}
