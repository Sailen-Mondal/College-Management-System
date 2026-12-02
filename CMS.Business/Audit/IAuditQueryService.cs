// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: Audit trail query service contract for searching immutable audit records (FR-RPT-04).

using CMS.Models.Audit;
using CMS.Models.Common;

namespace CMS.Business.Audit
{
    public interface IAuditQueryService
    {
        Task<PagedResult<AuditLogEntryDto>> SearchAsync(
            AuditLogSearchRequestDto request,
            CancellationToken cancellationToken = default);
    }
}
