// Author: Anushka
// Date: 2026-12-03
// Purpose: ADO.NET repository executing comm.usp_COM_InAppNotification_* stored procedures for the Notification Bell (FR-COM-02).

using CMS.DataAccess.Core;
using CMS.Models.Communication;
using Microsoft.Data.SqlClient;

namespace CMS.DataAccess.Communication
{
    public interface IInAppNotificationRepository
    {
        Task<long> CreateForUserAsync(
            long userId,
            string title,
            string message,
            string category,
            string? linkUrl = null,
            long? outboxJobId = null,
            string? correlationId = null,
            CancellationToken cancellationToken = default);

        Task<int> BroadcastAsync(
            string targetRoleCode,
            long? departmentId,
            string title,
            string message,
            string category,
            string? linkUrl = null,
            string? correlationId = null,
            CancellationToken cancellationToken = default);

        Task<int> MaterializeFromOutboxAsync(
            long? outboxJobId,
            string recipient,
            string title,
            string message,
            string category,
            string? linkUrl = null,
            string? correlationId = null,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<InAppNotificationDto>> ListByUserAsync(
            long userId,
            bool? unreadOnly = null,
            string? category = null,
            int maxRows = 50,
            CancellationToken cancellationToken = default);

        Task<int> GetUnreadCountAsync(long userId, CancellationToken cancellationToken = default);

        Task<InAppNotificationDto?> GetByIdAsync(long inAppNotificationId, CancellationToken cancellationToken = default);

        Task<int> MarkReadAsync(long userId, long? inAppNotificationId = null, CancellationToken cancellationToken = default);
    }

    public sealed class SqlInAppNotificationRepository : IInAppNotificationRepository
    {
        private readonly ISqlHelper _sqlHelper;

        public SqlInAppNotificationRepository(ISqlHelper sqlHelper)
        {
            ArgumentNullException.ThrowIfNull(sqlHelper);
            _sqlHelper = sqlHelper;
        }

        public Task<long> CreateForUserAsync(
            long userId,
            string title,
            string message,
            string category,
            string? linkUrl = null,
            long? outboxJobId = null,
            string? correlationId = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@UserId", userId),
                SqlParameterHelper.InputBigInt("@OutboxJobId", outboxJobId),
                SqlParameterHelper.InputString("@Title", title.Trim(), 200),
                SqlParameterHelper.InputString("@Message", message.Trim(), 1000),
                SqlParameterHelper.InputString("@Category", category.Trim(), 40),
                SqlParameterHelper.InputString("@LinkUrl", CommunicationReaderHelpers.NormalizeFilter(linkUrl), 300),
                SqlParameterHelper.InputString("@CorrelationId", CommunicationReaderHelpers.NormalizeFilter(correlationId), 64)
            };

            return _sqlHelper.ExecuteScalarAsync<long>("comm.usp_COM_InAppNotification_Create", parameters, cancellationToken);
        }

        public Task<int> BroadcastAsync(
            string targetRoleCode,
            long? departmentId,
            string title,
            string message,
            string category,
            string? linkUrl = null,
            string? correlationId = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputString("@TargetRoleCode", targetRoleCode.Trim(), 64),
                SqlParameterHelper.InputBigInt("@DepartmentId", departmentId),
                SqlParameterHelper.InputString("@Title", title.Trim(), 200),
                SqlParameterHelper.InputString("@Message", message.Trim(), 1000),
                SqlParameterHelper.InputString("@Category", category.Trim(), 40),
                SqlParameterHelper.InputString("@LinkUrl", CommunicationReaderHelpers.NormalizeFilter(linkUrl), 300),
                SqlParameterHelper.InputString("@CorrelationId", CommunicationReaderHelpers.NormalizeFilter(correlationId), 64)
            };

            return _sqlHelper.ExecuteScalarAsync<int>("comm.usp_COM_InAppNotification_Broadcast", parameters, cancellationToken);
        }

        public Task<int> MaterializeFromOutboxAsync(
            long? outboxJobId,
            string recipient,
            string title,
            string message,
            string category,
            string? linkUrl = null,
            string? correlationId = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@OutboxJobId", outboxJobId),
                SqlParameterHelper.InputString("@Recipient", recipient.Trim(), 256),
                SqlParameterHelper.InputString("@Title", title.Trim(), 200),
                SqlParameterHelper.InputString("@Message", message.Trim(), 1000),
                SqlParameterHelper.InputString("@Category", category.Trim(), 40),
                SqlParameterHelper.InputString("@LinkUrl", CommunicationReaderHelpers.NormalizeFilter(linkUrl), 300),
                SqlParameterHelper.InputString("@CorrelationId", CommunicationReaderHelpers.NormalizeFilter(correlationId), 64)
            };

            return _sqlHelper.ExecuteScalarAsync<int>("comm.usp_COM_InAppNotification_CreateFromOutbox", parameters, cancellationToken);
        }

        public Task<IReadOnlyList<InAppNotificationDto>> ListByUserAsync(
            long userId,
            bool? unreadOnly = null,
            string? category = null,
            int maxRows = 50,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@UserId", userId),
                SqlParameterHelper.InputBool("@UnreadOnly", unreadOnly),
                SqlParameterHelper.InputString("@Category", CommunicationReaderHelpers.NormalizeFilter(category), 40),
                SqlParameterHelper.InputInt("@MaxRows", maxRows)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "comm.usp_COM_InAppNotification_ListByUser",
                MapNotification,
                parameters,
                cancellationToken);
        }

        public Task<int> GetUnreadCountAsync(long userId, CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@UserId", userId)
            };

            return _sqlHelper.ExecuteScalarAsync<int>("comm.usp_COM_InAppNotification_GetUnreadCount", parameters, cancellationToken);
        }

        public Task<InAppNotificationDto?> GetByIdAsync(long inAppNotificationId, CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@InAppNotificationId", inAppNotificationId)
            };

            return _sqlHelper.ExecuteSingleAsync(
                "comm.usp_COM_InAppNotification_GetById",
                MapNotification,
                parameters,
                cancellationToken);
        }

        public Task<int> MarkReadAsync(long userId, long? inAppNotificationId = null, CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@UserId", userId),
                SqlParameterHelper.InputBigInt("@InAppNotificationId", inAppNotificationId)
            };

            return _sqlHelper.ExecuteScalarAsync<int>("comm.usp_COM_InAppNotification_MarkRead", parameters, cancellationToken);
        }

        private static InAppNotificationDto MapNotification(SqlDataReader reader)
        {
            return new InAppNotificationDto
            {
                InAppNotificationId = reader.GetInt64(reader.GetOrdinal("InAppNotificationId")),
                UserId = reader.GetInt64(reader.GetOrdinal("UserId")),
                OutboxJobId = CommunicationReaderHelpers.GetNullableInt64(reader, "OutboxJobId"),
                Title = reader.GetString(reader.GetOrdinal("Title")),
                Message = reader.GetString(reader.GetOrdinal("Message")),
                Category = reader.GetString(reader.GetOrdinal("Category")),
                LinkUrl = CommunicationReaderHelpers.GetNullableString(reader, "LinkUrl"),
                IsRead = reader.GetBoolean(reader.GetOrdinal("IsRead")),
                ReadAtUtc = CommunicationReaderHelpers.GetNullableDateTime(reader, "ReadAtUtc"),
                CorrelationId = CommunicationReaderHelpers.GetNullableString(reader, "CorrelationId"),
                CreatedAtUtc = reader.GetDateTime(reader.GetOrdinal("CreatedAtUtc"))
            };
        }
    }
}
