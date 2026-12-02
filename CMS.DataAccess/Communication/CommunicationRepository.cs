// Author: Anushka
// Date: 2026-12-02
// Purpose: ADO.NET repository executing comm.usp_COM_* stored procedures for templates, outbox enqueue/monitoring, and SMS sandbox.

using CMS.DataAccess.Core;
using CMS.Models.Communication;
using Microsoft.Data.SqlClient;

namespace CMS.DataAccess.Communication
{
    public sealed class OutboxEnqueueDto
    {
        public string JobType { get; set; } = string.Empty;
        public string Channel { get; set; } = NotificationChannels.Email;
        public string Recipient { get; set; } = string.Empty;
        public string? Subject { get; set; }
        public string PayloadJson { get; set; } = "{}";
        public int MaxAttempts { get; set; } = 5;
        public DateTime? NextAttemptUtc { get; set; }
        public string? CorrelationId { get; set; }
    }

    public interface ICommunicationRepository
    {
        Task<long> EnqueueOutboxJobAsync(OutboxEnqueueDto request, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<OutboxJobSummaryDto>> ListOutboxJobsAsync(string? status = null, string? channel = null, string? jobType = null, int maxRows = 100, CancellationToken cancellationToken = default);
        Task<int> RetryDeadLetterJobAsync(long outboxJobId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<NotificationTemplateDto>> ListTemplatesAsync(string? channel = null, bool? activeOnly = null, CancellationToken cancellationToken = default);
        Task<NotificationTemplateDto?> GetTemplateByCodeAsync(string templateCode, CancellationToken cancellationToken = default);
        Task<long> UpsertTemplateAsync(UpsertNotificationTemplateRequest request, CancellationToken cancellationToken = default);

        Task<long> InsertSmsSandboxAsync(long? outboxJobId, string recipientMobile, string messageText, string jobType, string? dltTemplateId, string? correlationId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<SmsSandboxMessageDto>> ListSmsSandboxAsync(string? recipientMobile = null, string? jobType = null, int maxRows = 50, CancellationToken cancellationToken = default);
    }

    public sealed class SqlCommunicationRepository : ICommunicationRepository
    {
        private readonly ISqlHelper _sqlHelper;

        public SqlCommunicationRepository(ISqlHelper sqlHelper)
        {
            ArgumentNullException.ThrowIfNull(sqlHelper);
            _sqlHelper = sqlHelper;
        }

        public Task<long> EnqueueOutboxJobAsync(OutboxEnqueueDto request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var parameters = new[]
            {
                SqlParameterHelper.InputString("@JobType", request.JobType, 64),
                SqlParameterHelper.InputString("@Channel", request.Channel, 32),
                SqlParameterHelper.InputString("@Recipient", request.Recipient, 256),
                SqlParameterHelper.InputString("@Subject", request.Subject, 256),
                SqlParameterHelper.InputString("@PayloadJson", request.PayloadJson),
                SqlParameterHelper.InputInt("@MaxAttempts", request.MaxAttempts),
                SqlParameterHelper.InputDateTime2("@NextAttemptUtc", request.NextAttemptUtc),
                SqlParameterHelper.InputString("@CorrelationId", request.CorrelationId, 64)
            };

            return _sqlHelper.ExecuteScalarAsync<long>("comm.usp_COM_OutboxJob_Enqueue", parameters, cancellationToken);
        }

        public Task<IReadOnlyList<OutboxJobSummaryDto>> ListOutboxJobsAsync(
            string? status = null,
            string? channel = null,
            string? jobType = null,
            int maxRows = 100,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputString("@Status", NormalizeFilter(status), 24),
                SqlParameterHelper.InputString("@Channel", NormalizeFilter(channel), 32),
                SqlParameterHelper.InputString("@JobType", NormalizeFilter(jobType), 64),
                SqlParameterHelper.InputInt("@MaxRows", maxRows)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "comm.usp_COM_OutboxJob_List",
                static reader => new OutboxJobSummaryDto
                {
                    OutboxJobId = reader.GetInt64(reader.GetOrdinal("OutboxJobId")),
                    JobType = reader.GetString(reader.GetOrdinal("JobType")),
                    Channel = reader.GetString(reader.GetOrdinal("Channel")),
                    Recipient = reader.GetString(reader.GetOrdinal("Recipient")),
                    Subject = GetNullableString(reader, "Subject"),
                    PayloadJson = reader.GetString(reader.GetOrdinal("PayloadJson")),
                    Status = reader.GetString(reader.GetOrdinal("Status")),
                    AttemptCount = reader.GetInt32(reader.GetOrdinal("AttemptCount")),
                    MaxAttempts = reader.GetInt32(reader.GetOrdinal("MaxAttempts")),
                    NextAttemptUtc = reader.GetDateTime(reader.GetOrdinal("NextAttemptUtc")),
                    LastError = GetNullableString(reader, "LastError"),
                    CorrelationId = GetNullableString(reader, "CorrelationId"),
                    CreatedAtUtc = reader.GetDateTime(reader.GetOrdinal("CreatedAtUtc")),
                    ProcessedAtUtc = GetNullableDateTime(reader, "ProcessedAtUtc")
                },
                parameters,
                cancellationToken);
        }

        public Task<int> RetryDeadLetterJobAsync(long outboxJobId, CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@OutboxJobId", outboxJobId)
            };

            return _sqlHelper.ExecuteScalarAsync<int>("comm.usp_COM_OutboxJob_RetryDeadLetter", parameters, cancellationToken);
        }

        public Task<IReadOnlyList<NotificationTemplateDto>> ListTemplatesAsync(
            string? channel = null,
            bool? activeOnly = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputString("@Channel", NormalizeFilter(channel), 32),
                SqlParameterHelper.InputBool("@ActiveOnly", activeOnly)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "comm.usp_COM_NotificationTemplate_List",
                MapTemplate,
                parameters,
                cancellationToken);
        }

        public Task<NotificationTemplateDto?> GetTemplateByCodeAsync(string templateCode, CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputString("@TemplateCode", templateCode, 64)
            };

            return _sqlHelper.ExecuteSingleAsync(
                "comm.usp_COM_NotificationTemplate_GetByCode",
                MapTemplate,
                parameters,
                cancellationToken);
        }

        public Task<long> UpsertTemplateAsync(UpsertNotificationTemplateRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@TemplateId", request.TemplateId),
                SqlParameterHelper.InputString("@TemplateCode", request.TemplateCode, 64),
                SqlParameterHelper.InputString("@TemplateName", request.TemplateName, 150),
                SqlParameterHelper.InputString("@Channel", request.Channel, 32),
                SqlParameterHelper.InputString("@SubjectTemplate", request.SubjectTemplate, 256),
                SqlParameterHelper.InputString("@BodyTemplate", request.BodyTemplate),
                SqlParameterHelper.InputString("@DltTemplateId", request.DltTemplateId, 64),
                SqlParameterHelper.InputBool("@IsActive", request.IsActive)
            };

            return _sqlHelper.ExecuteScalarAsync<long>("comm.usp_COM_NotificationTemplate_Upsert", parameters, cancellationToken);
        }

        public Task<long> InsertSmsSandboxAsync(
            long? outboxJobId,
            string recipientMobile,
            string messageText,
            string jobType,
            string? dltTemplateId,
            string? correlationId,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@OutboxJobId", outboxJobId),
                SqlParameterHelper.InputString("@RecipientMobile", recipientMobile, 32),
                SqlParameterHelper.InputString("@MessageText", messageText, 1000),
                SqlParameterHelper.InputString("@JobType", jobType, 64),
                SqlParameterHelper.InputString("@DltTemplateId", dltTemplateId, 64),
                SqlParameterHelper.InputString("@CorrelationId", correlationId, 64)
            };

            return _sqlHelper.ExecuteScalarAsync<long>("comm.usp_COM_SmsSandbox_Insert", parameters, cancellationToken);
        }

        public Task<IReadOnlyList<SmsSandboxMessageDto>> ListSmsSandboxAsync(
            string? recipientMobile = null,
            string? jobType = null,
            int maxRows = 50,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputString("@RecipientMobile", NormalizeFilter(recipientMobile), 32),
                SqlParameterHelper.InputString("@JobType", NormalizeFilter(jobType), 64),
                SqlParameterHelper.InputInt("@MaxRows", maxRows)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "comm.usp_COM_SmsSandbox_List",
                static reader => new SmsSandboxMessageDto
                {
                    SmsSandboxMessageId = reader.GetInt64(reader.GetOrdinal("SmsSandboxMessageId")),
                    OutboxJobId = GetNullableInt64(reader, "OutboxJobId"),
                    RecipientMobile = reader.GetString(reader.GetOrdinal("RecipientMobile")),
                    MessageText = reader.GetString(reader.GetOrdinal("MessageText")),
                    JobType = reader.GetString(reader.GetOrdinal("JobType")),
                    DltTemplateId = GetNullableString(reader, "DltTemplateId"),
                    CorrelationId = GetNullableString(reader, "CorrelationId"),
                    CreatedAtUtc = reader.GetDateTime(reader.GetOrdinal("CreatedAtUtc"))
                },
                parameters,
                cancellationToken);
        }

        private static NotificationTemplateDto MapTemplate(SqlDataReader reader)
        {
            return new NotificationTemplateDto
            {
                TemplateId = reader.GetInt64(reader.GetOrdinal("TemplateId")),
                TemplateCode = reader.GetString(reader.GetOrdinal("TemplateCode")),
                TemplateName = reader.GetString(reader.GetOrdinal("TemplateName")),
                Channel = reader.GetString(reader.GetOrdinal("Channel")),
                SubjectTemplate = GetNullableString(reader, "SubjectTemplate"),
                BodyTemplate = reader.GetString(reader.GetOrdinal("BodyTemplate")),
                DltTemplateId = GetNullableString(reader, "DltTemplateId"),
                IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                CreatedAtUtc = reader.GetDateTime(reader.GetOrdinal("CreatedAtUtc")),
                UpdatedAtUtc = reader.GetDateTime(reader.GetOrdinal("UpdatedAtUtc"))
            };
        }

        private static string? NormalizeFilter(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static string? GetNullableString(SqlDataReader reader, string columnName)
        {
            var ordinal = reader.GetOrdinal(columnName);
            return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
        }

        private static long? GetNullableInt64(SqlDataReader reader, string columnName)
        {
            var ordinal = reader.GetOrdinal(columnName);
            return reader.IsDBNull(ordinal) ? null : reader.GetInt64(ordinal);
        }

        private static DateTime? GetNullableDateTime(SqlDataReader reader, string columnName)
        {
            var ordinal = reader.GetOrdinal(columnName);
            return reader.IsDBNull(ordinal) ? null : reader.GetDateTime(ordinal);
        }
    }
}
