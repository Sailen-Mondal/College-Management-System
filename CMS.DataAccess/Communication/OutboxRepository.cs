// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Outbox repository executing comm.usp_COM_OutboxJob_* stored procedures via ADO.NET.

using CMS.DataAccess.Core;

namespace CMS.DataAccess.Communication
{
    public sealed class OutboxJobDto
    {
        public long OutboxJobId { get; set; }

        public string JobType { get; set; } = string.Empty;

        public string Channel { get; set; } = string.Empty;

        public string Recipient { get; set; } = string.Empty;

        public string? Subject { get; set; }

        public string PayloadJson { get; set; } = string.Empty;

        public string Status { get; set; } = string.Empty;

        public int AttemptCount { get; set; }

        public int MaxAttempts { get; set; }

        public string? CorrelationId { get; set; }

        public DateTime CreatedAtUtc { get; set; }
    }

    public interface IOutboxRepository
    {
        Task<IReadOnlyList<OutboxJobDto>> ClaimBatchAsync(
            int batchSize,
            string workerId,
            int lockDurationSeconds,
            CancellationToken cancellationToken = default);

        Task<int> MarkCompleteAsync(
            long outboxJobId,
            string? workerId = null,
            CancellationToken cancellationToken = default);

        Task<int> MarkFailedAsync(
            long outboxJobId,
            string errorMessage,
            int retryDelaySeconds = 60,
            string? workerId = null,
            CancellationToken cancellationToken = default);
    }

    public sealed class SqlOutboxRepository : IOutboxRepository
    {
        public const string ClaimBatchStoredProcedure = "comm.usp_COM_OutboxJob_ClaimBatch";
        public const string MarkCompleteStoredProcedure = "comm.usp_COM_OutboxJob_MarkComplete";
        public const string MarkFailedStoredProcedure = "comm.usp_COM_OutboxJob_MarkFailed";

        private readonly ISqlHelper _sqlHelper;

        public SqlOutboxRepository(ISqlHelper sqlHelper)
        {
            ArgumentNullException.ThrowIfNull(sqlHelper);
            _sqlHelper = sqlHelper;
        }

        public Task<IReadOnlyList<OutboxJobDto>> ClaimBatchAsync(
            int batchSize,
            string workerId,
            int lockDurationSeconds,
            CancellationToken cancellationToken = default)
        {
            var safeBatchSize = batchSize > 0 ? batchSize : 20;
            var safeWorkerId = string.IsNullOrWhiteSpace(workerId) ? "cms-worker-default" : workerId;
            var safeLockSeconds = lockDurationSeconds > 0 ? lockDurationSeconds : 120;

            var parameters = new[]
            {
                SqlParameterHelper.InputInt("@BatchSize", safeBatchSize),
                SqlParameterHelper.InputString("@WorkerId", safeWorkerId, 128),
                SqlParameterHelper.InputInt("@LockDurationSeconds", safeLockSeconds)
            };

            return _sqlHelper.ExecuteReaderAsync(
                ClaimBatchStoredProcedure,
                static reader => new OutboxJobDto
                {
                    OutboxJobId = reader.GetInt64(reader.GetOrdinal("OutboxJobId")),
                    JobType = reader.GetString(reader.GetOrdinal("JobType")),
                    Channel = reader.GetString(reader.GetOrdinal("Channel")),
                    Recipient = reader.GetString(reader.GetOrdinal("Recipient")),
                    Subject = reader.IsDBNull(reader.GetOrdinal("Subject")) ? null : reader.GetString(reader.GetOrdinal("Subject")),
                    PayloadJson = reader.GetString(reader.GetOrdinal("PayloadJson")),
                    Status = reader.GetString(reader.GetOrdinal("Status")),
                    AttemptCount = reader.GetInt32(reader.GetOrdinal("AttemptCount")),
                    MaxAttempts = reader.GetInt32(reader.GetOrdinal("MaxAttempts")),
                    CorrelationId = reader.IsDBNull(reader.GetOrdinal("CorrelationId")) ? null : reader.GetString(reader.GetOrdinal("CorrelationId")),
                    CreatedAtUtc = reader.GetDateTime(reader.GetOrdinal("CreatedAtUtc"))
                },
                parameters,
                cancellationToken);
        }

        public async Task<int> MarkCompleteAsync(
            long outboxJobId,
            string? workerId = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@OutboxJobId", outboxJobId),
                SqlParameterHelper.InputString("@WorkerId", workerId, 128)
            };

            var updated = await _sqlHelper
                .ExecuteScalarAsync<int>(MarkCompleteStoredProcedure, parameters, cancellationToken)
                .ConfigureAwait(false);
            return updated;
        }

        public async Task<int> MarkFailedAsync(
            long outboxJobId,
            string errorMessage,
            int retryDelaySeconds = 60,
            string? workerId = null,
            CancellationToken cancellationToken = default)
        {
            var safeError = string.IsNullOrWhiteSpace(errorMessage) ? "Outbox processing failed." : errorMessage;
            if (safeError.Length > 2000)
            {
                safeError = safeError[..2000];
            }

            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@OutboxJobId", outboxJobId),
                SqlParameterHelper.InputString("@ErrorMessage", safeError, 2000),
                SqlParameterHelper.InputInt("@RetryDelaySeconds", retryDelaySeconds > 0 ? retryDelaySeconds : 60),
                SqlParameterHelper.InputString("@WorkerId", workerId, 128)
            };

            var updated = await _sqlHelper
                .ExecuteScalarAsync<int>(MarkFailedStoredProcedure, parameters, cancellationToken)
                .ConfigureAwait(false);
            return updated;
        }
    }
}
