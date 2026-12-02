// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Audit repository executing audit.usp_AUD_AuditLog_Insert and audit.usp_AUD_AuditLog_Search via stored procedures.

using CMS.DataAccess.Core;
using CMS.Models.Audit;
using CMS.Models.Common;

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

        Task<PagedResult<AuditLogEntryDto>> SearchAsync(
            AuditLogSearchRequestDto request,
            CancellationToken cancellationToken = default);
    }

    public sealed class SqlAuditRepository : IAuditRepository
    {
        public const string InsertStoredProcedure = "audit.usp_AUD_AuditLog_Insert";
        public const string SearchStoredProcedure = "audit.usp_AUD_AuditLog_Search";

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

        public Task<PagedResult<AuditLogEntryDto>> SearchAsync(
            AuditLogSearchRequestDto request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            request.Normalize(200);

            var parameters = new[]
            {
                SqlParameterHelper.InputString("@ModuleCode", NormalizeFilter(request.ModuleCode), 32),
                SqlParameterHelper.InputString("@EntityName", NormalizeFilter(request.EntityName), 128),
                SqlParameterHelper.InputString("@EntityId", NormalizeFilter(request.EntityId), 64),
                SqlParameterHelper.InputString("@Action", NormalizeFilter(request.Action), 32),
                SqlParameterHelper.InputBigInt("@UserId", request.UserId),
                SqlParameterHelper.InputDateTime2("@FromUtc", request.FromUtc?.UtcDateTime, scale: 7),
                SqlParameterHelper.InputDateTime2("@ToUtc", request.ToUtc?.UtcDateTime, scale: 7),
                SqlParameterHelper.InputInt("@PageNumber", request.PageNumber),
                SqlParameterHelper.InputInt("@PageSize", request.PageSize),
                SqlParameterHelper.InputString("@SearchTerm", NormalizeFilter(request.SearchTerm), 150),
                SqlParameterHelper.InputString("@CorrelationId", NormalizeFilter(request.CorrelationId), 64)
            };

            return _sqlHelper.ExecutePagedAsync(
                SearchStoredProcedure,
                static reader => new AuditLogEntryDto
                {
                    AuditLogId = reader.GetInt64(reader.GetOrdinal("AuditLogId")),
                    ModuleCode = reader.GetString(reader.GetOrdinal("ModuleCode")),
                    EntityName = reader.GetString(reader.GetOrdinal("EntityName")),
                    EntityId = reader.GetString(reader.GetOrdinal("EntityId")),
                    Action = reader.GetString(reader.GetOrdinal("Action")),
                    UserId = GetNullableInt64(reader, "UserId"),
                    UserName = GetNullableString(reader, "UserName"),
                    UserRole = GetNullableString(reader, "UserRole"),
                    OldValuesJson = GetNullableString(reader, "OldValuesJson"),
                    NewValuesJson = GetNullableString(reader, "NewValuesJson"),
                    IpAddress = GetNullableString(reader, "IpAddress"),
                    CorrelationId = GetNullableString(reader, "CorrelationId"),
                    IsPiiScrubbed = reader.GetBoolean(reader.GetOrdinal("IsPiiScrubbed")),
                    CreatedAtUtc = new DateTimeOffset(DateTime.SpecifyKind(
                        reader.GetDateTime(reader.GetOrdinal("CreatedAtUtc")),
                        DateTimeKind.Utc))
                },
                parameters,
                request.PageNumber,
                request.PageSize,
                cancellationToken);
        }

        private static string? NormalizeFilter(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static string? GetNullableString(Microsoft.Data.SqlClient.SqlDataReader reader, string columnName)
        {
            var ordinal = reader.GetOrdinal(columnName);
            return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
        }

        private static long? GetNullableInt64(Microsoft.Data.SqlClient.SqlDataReader reader, string columnName)
        {
            var ordinal = reader.GetOrdinal(columnName);
            return reader.IsDBNull(ordinal) ? null : reader.GetInt64(ordinal);
        }
    }
}
