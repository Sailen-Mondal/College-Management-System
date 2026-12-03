// Author: Anushka
// Date: 2026-12-03
// Purpose: ADO.NET repository executing comm.usp_COM_Notice_* stored procedures for targeted notices and circulars (FR-COM-01).

using System.Text.Json;
using CMS.DataAccess.Core;
using CMS.Models.Communication;
using Microsoft.Data.SqlClient;

namespace CMS.DataAccess.Communication
{
    public interface INoticeRepository
    {
        Task<long> UpsertNoticeAsync(
            UpsertNoticeRequest request,
            long? actorUserId,
            string? actorName,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<NoticeDto>> ListNoticesAsync(
            string? status = null,
            string? category = null,
            string? priority = null,
            long? academicYearId = null,
            string? roleCodesCsv = null,
            long? departmentId = null,
            long? programId = null,
            string? batchLabel = null,
            bool matchTargetsOnly = false,
            bool includeExpired = false,
            string? searchTerm = null,
            int maxRows = 100,
            CancellationToken cancellationToken = default);

        Task<NoticeDto?> GetNoticeByIdAsync(long noticeId, CancellationToken cancellationToken = default);

        Task<int> UpdateNoticeStatusAsync(
            long noticeId,
            string newStatus,
            bool? isPinned,
            long? actorUserId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<NoticeRecipientDto>> GetNoticeTargetRecipientsAsync(
            long noticeId,
            CancellationToken cancellationToken = default);
    }

    public sealed class SqlNoticeRepository : INoticeRepository
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
        private readonly ISqlHelper _sqlHelper;

        public SqlNoticeRepository(ISqlHelper sqlHelper)
        {
            ArgumentNullException.ThrowIfNull(sqlHelper);
            _sqlHelper = sqlHelper;
        }

        public Task<long> UpsertNoticeAsync(
            UpsertNoticeRequest request,
            long? actorUserId,
            string? actorName,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var targets = request.Targets ?? new List<NoticeTargetInput>();
            var targetsJson = targets.Count > 0 ? JsonSerializer.Serialize(targets, JsonOptions) : null;

            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@NoticeId", request.NoticeId),
                SqlParameterHelper.InputString("@NoticeNumber", CommunicationReaderHelpers.NormalizeFilter(request.NoticeNumber), 40),
                SqlParameterHelper.InputString("@Title", request.Title.Trim(), 200),
                SqlParameterHelper.InputString("@Category", request.Category.Trim(), 40),
                SqlParameterHelper.InputString("@Priority", request.Priority.Trim(), 20),
                SqlParameterHelper.InputString("@Summary", CommunicationReaderHelpers.NormalizeFilter(request.Summary), 400),
                SqlParameterHelper.InputString("@Body", request.Body.Trim()),
                SqlParameterHelper.InputBool("@IsPinned", request.IsPinned),
                SqlParameterHelper.InputString("@Status", request.Status.Trim(), 24),
                SqlParameterHelper.InputBigInt("@AcademicYearId", request.AcademicYearId),
                SqlParameterHelper.InputDateTime2("@ExpiresAtUtc", request.ExpiresAtUtc),
                SqlParameterHelper.InputBigInt("@ActorUserId", actorUserId),
                SqlParameterHelper.InputString("@ActorName", CommunicationReaderHelpers.NormalizeFilter(actorName), 150),
                SqlParameterHelper.InputString("@TargetsJson", targetsJson)
            };

            return _sqlHelper.ExecuteScalarAsync<long>("comm.usp_COM_Notice_Upsert", parameters, cancellationToken);
        }

        public Task<IReadOnlyList<NoticeDto>> ListNoticesAsync(
            string? status = null,
            string? category = null,
            string? priority = null,
            long? academicYearId = null,
            string? roleCodesCsv = null,
            long? departmentId = null,
            long? programId = null,
            string? batchLabel = null,
            bool matchTargetsOnly = false,
            bool includeExpired = false,
            string? searchTerm = null,
            int maxRows = 100,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputString("@Status", CommunicationReaderHelpers.NormalizeFilter(status), 24),
                SqlParameterHelper.InputString("@Category", CommunicationReaderHelpers.NormalizeFilter(category), 40),
                SqlParameterHelper.InputString("@Priority", CommunicationReaderHelpers.NormalizeFilter(priority), 20),
                SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId),
                SqlParameterHelper.InputString("@RoleCodesCsv", CommunicationReaderHelpers.NormalizeFilter(roleCodesCsv), 500),
                SqlParameterHelper.InputBigInt("@DepartmentId", departmentId),
                SqlParameterHelper.InputBigInt("@ProgramId", programId),
                SqlParameterHelper.InputString("@BatchLabel", CommunicationReaderHelpers.NormalizeFilter(batchLabel), 64),
                SqlParameterHelper.InputBool("@MatchTargetsOnly", matchTargetsOnly),
                SqlParameterHelper.InputBool("@IncludeExpired", includeExpired),
                SqlParameterHelper.InputString("@SearchTerm", CommunicationReaderHelpers.NormalizeFilter(searchTerm), 150),
                SqlParameterHelper.InputInt("@MaxRows", maxRows)
            };

            return _sqlHelper.ExecuteReaderAsync("comm.usp_COM_Notice_List", MapNotice, parameters, cancellationToken);
        }

        public Task<NoticeDto?> GetNoticeByIdAsync(long noticeId, CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@NoticeId", noticeId)
            };

            return _sqlHelper.ExecuteSingleAsync("comm.usp_COM_Notice_GetById", MapNotice, parameters, cancellationToken);
        }

        public Task<int> UpdateNoticeStatusAsync(
            long noticeId,
            string newStatus,
            bool? isPinned,
            long? actorUserId,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@NoticeId", noticeId),
                SqlParameterHelper.InputString("@NewStatus", newStatus.Trim(), 24),
                SqlParameterHelper.InputBool("@IsPinned", isPinned),
                SqlParameterHelper.InputBigInt("@ActorUserId", actorUserId)
            };

            return _sqlHelper.ExecuteScalarAsync<int>("comm.usp_COM_Notice_UpdateStatus", parameters, cancellationToken);
        }

        public Task<IReadOnlyList<NoticeRecipientDto>> GetNoticeTargetRecipientsAsync(
            long noticeId,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@NoticeId", noticeId)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "comm.usp_COM_Notice_GetTargetRecipients",
                static reader => new NoticeRecipientDto
                {
                    UserId = reader.GetInt64(reader.GetOrdinal("UserId")),
                    Username = reader.GetString(reader.GetOrdinal("Username")),
                    Email = reader.GetString(reader.GetOrdinal("Email")),
                    FullName = reader.GetString(reader.GetOrdinal("FullName"))
                },
                parameters,
                cancellationToken);
        }

        private static NoticeDto MapNotice(SqlDataReader reader)
        {
            var targetsJson = CommunicationReaderHelpers.GetNullableString(reader, "TargetsJson");
            var targets = string.IsNullOrWhiteSpace(targetsJson)
                ? new List<NoticeTargetDto>()
                : JsonSerializer.Deserialize<List<NoticeTargetDto>>(targetsJson, JsonOptions) ?? new List<NoticeTargetDto>();

            return new NoticeDto
            {
                NoticeId = reader.GetInt64(reader.GetOrdinal("NoticeId")),
                NoticeNumber = reader.GetString(reader.GetOrdinal("NoticeNumber")),
                Title = reader.GetString(reader.GetOrdinal("Title")),
                Category = reader.GetString(reader.GetOrdinal("Category")),
                Priority = reader.GetString(reader.GetOrdinal("Priority")),
                Summary = CommunicationReaderHelpers.GetNullableString(reader, "Summary"),
                Body = reader.GetString(reader.GetOrdinal("Body")),
                IsPinned = reader.GetBoolean(reader.GetOrdinal("IsPinned")),
                Status = reader.GetString(reader.GetOrdinal("Status")),
                AcademicYearId = CommunicationReaderHelpers.GetNullableInt64(reader, "AcademicYearId"),
                AcademicYearCode = CommunicationReaderHelpers.GetNullableString(reader, "AcademicYearCode"),
                PublishedAtUtc = CommunicationReaderHelpers.GetNullableDateTime(reader, "PublishedAtUtc"),
                ExpiresAtUtc = CommunicationReaderHelpers.GetNullableDateTime(reader, "ExpiresAtUtc"),
                CreatedByUserId = CommunicationReaderHelpers.GetNullableInt64(reader, "CreatedByUserId"),
                CreatedByName = CommunicationReaderHelpers.GetNullableString(reader, "CreatedByName"),
                PublishedByUserId = CommunicationReaderHelpers.GetNullableInt64(reader, "PublishedByUserId"),
                CreatedAtUtc = reader.GetDateTime(reader.GetOrdinal("CreatedAtUtc")),
                UpdatedAtUtc = reader.GetDateTime(reader.GetOrdinal("UpdatedAtUtc")),
                Targets = targets
            };
        }
    }
}
