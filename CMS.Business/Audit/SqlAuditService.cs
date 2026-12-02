// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: IAuditService implementation persisting statutory audit events via IAuditRepository.

using CMS.Business.Common;
using CMS.DataAccess.Audit;

namespace CMS.Business.Audit
{
    public sealed class SqlAuditService : IAuditService
    {
        private readonly IAuditRepository _auditRepository;
        private readonly ICurrentUserContext? _currentUser;

        public SqlAuditService(IAuditRepository auditRepository, ICurrentUserContext? currentUser = null)
        {
            ArgumentNullException.ThrowIfNull(auditRepository);
            _auditRepository = auditRepository;
            _currentUser = currentUser;
        }

        public async Task WriteAsync(AuditLogWriteRequest entry, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(entry);

            if (string.IsNullOrWhiteSpace(entry.Action))
            {
                throw new ArgumentException("Audit action is required.", nameof(entry));
            }

            if (string.IsNullOrWhiteSpace(entry.EntityName))
            {
                throw new ArgumentException("Audit entity name is required.", nameof(entry));
            }

            if (string.IsNullOrWhiteSpace(entry.EntityId))
            {
                throw new ArgumentException("Audit entity ID is required.", nameof(entry));
            }

            var entityName = Truncate(entry.EntityName.Trim(), 128)!;
            var moduleCode = ResolveModuleCode(entityName);
            var roleValue = _currentUser is { RoleCodes.Count: > 0 }
                ? Truncate(string.Join(",", _currentUser.RoleCodes), 64)
                : null;

            var insertDto = new AuditLogInsertDto
            {
                ModuleCode = moduleCode,
                EntityName = entityName,
                EntityId = Truncate(entry.EntityId.Trim(), 64)!,
                Action = Truncate(entry.Action.Trim().ToUpperInvariant(), 32)!,
                UserId = entry.UserId ?? _currentUser?.UserId,
                UserName = Truncate(_currentUser?.Username, 150),
                UserRole = roleValue,
                OldValuesJson = entry.OldValuesJson,
                NewValuesJson = entry.NewValuesJson,
                IpAddress = Truncate(!string.IsNullOrWhiteSpace(entry.IpAddress) ? entry.IpAddress : _currentUser?.IpAddress, 45),
                CorrelationId = Truncate(!string.IsNullOrWhiteSpace(entry.CorrelationId) ? entry.CorrelationId : _currentUser?.CorrelationId, 64)
            };

            await _auditRepository.InsertAsync(insertDto, cancellationToken).ConfigureAwait(false);
        }

        private static string ResolveModuleCode(string entityName)
        {
            var dotIndex = entityName.IndexOf('.', StringComparison.Ordinal);
            if (dotIndex > 0)
            {
                var prefix = entityName[..dotIndex].Trim();
                if (!string.IsNullOrEmpty(prefix))
                {
                    return Truncate(prefix.ToUpperInvariant(), 32)!;
                }
            }

            return "SYS";
        }

        private static string? Truncate(string? value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            var trimmed = value.Trim();
            return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
        }
    }
}
