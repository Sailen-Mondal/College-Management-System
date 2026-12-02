// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: Audit log query service validating search parameters and delegating to IAuditRepository.

using CMS.DataAccess.Audit;
using CMS.Models.Audit;
using CMS.Models.Common;

namespace CMS.Business.Audit
{
    public sealed class AuditQueryService : IAuditQueryService
    {
        private readonly IAuditRepository _auditRepository;

        public AuditQueryService(IAuditRepository auditRepository)
        {
            ArgumentNullException.ThrowIfNull(auditRepository);
            _auditRepository = auditRepository;
        }

        public Task<PagedResult<AuditLogEntryDto>> SearchAsync(
            AuditLogSearchRequestDto request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (request.FromUtc.HasValue && request.ToUtc.HasValue && request.FromUtc.Value > request.ToUtc.Value)
            {
                throw new ArgumentException("FromUtc cannot be later than ToUtc.", nameof(request));
            }

            request.Normalize(200);
            request.ModuleCode = NormalizeCode(request.ModuleCode);
            request.EntityName = NormalizeText(request.EntityName);
            request.EntityId = NormalizeText(request.EntityId);
            request.Action = NormalizeCode(request.Action);

            return _auditRepository.SearchAsync(request, cancellationToken);
        }

        private static string? NormalizeText(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static string? NormalizeCode(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();
        }
    }
}
