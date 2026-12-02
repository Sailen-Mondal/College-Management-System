// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Audit repository executing audit.usp_AUD_AuditLog_Insert via parameterized stored procedures.

using CMS.DataAccess.Core;

namespace CMS.DataAccess.Audit
{
    public sealed class AuditLogInsertDto
    {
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
    }

    public interface IAuditRepository
    {
        Task<long> InsertAsync(AuditLogInsertDto entry, CancellationToken cancellationToken = default);
    }

    public sealed class SqlAuditRepository : IAuditRepository
    {
        public const string InsertStoredProcedure = "audit.usp_AUD_AuditLog_Insert";

        private readonly ISqlHelper _sqlHelper;

        public SqlAuditRepository(ISqlHelper sqlHelper)
        {
            ArgumentNullException.ThrowIfNull(sqlHelper);
            _sqlHelper = sqlHelper;
        }

        public async Task<long> InsertAsync(AuditLogInsertDto entry, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(entry);

            var parameters = new[]
            {
                SqlParameterHelper.InputString("@ModuleCode", entry.ModuleCode, 32),
                SqlParameterHelper.InputString("@EntityName", entry.EntityName, 128),
                SqlParameterHelper.InputString("@EntityId", entry.EntityId, 64),
                SqlParameterHelper.InputString("@Action", entry.Action, 32),
                SqlParameterHelper.InputBigInt("@UserId", entry.UserId),
                SqlParameterHelper.InputString("@UserName", entry.UserName, 150),
                SqlParameterHelper.InputString("@UserRole", entry.UserRole, 64),
                SqlParameterHelper.InputString("@OldValuesJson", entry.OldValuesJson),
                SqlParameterHelper.InputString("@NewValuesJson", entry.NewValuesJson),
                SqlParameterHelper.InputString("@IpAddress", entry.IpAddress, 45),
                SqlParameterHelper.InputString("@CorrelationId", entry.CorrelationId, 64)
            };

            return await _sqlHelper
                .ExecuteScalarAsync<long>(InsertStoredProcedure, parameters, cancellationToken)
                .ConfigureAwait(false);
        }
    }
}
