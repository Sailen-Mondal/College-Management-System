// Author: Anushka
// Date: 2026-12-03
// Purpose: ADO.NET repository executing comm.usp_COM_AcademicEvent_* stored procedures for Academic Events Calendar (FR-COM-03).

using CMS.DataAccess.Core;
using CMS.Models.Communication;
using Microsoft.Data.SqlClient;

namespace CMS.DataAccess.Communication
{
    public interface IAcademicEventRepository
    {
        Task<long> UpsertEventAsync(
            UpsertAcademicEventRequest request,
            long? actorUserId,
            string? actorName,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<AcademicEventDto>> ListEventsAsync(
            long? academicYearId = null,
            long? departmentId = null,
            string? eventType = null,
            string? status = null,
            DateTime? fromUtc = null,
            DateTime? toUtc = null,
            string? roleCodesCsv = null,
            bool matchAudience = false,
            bool includeCancelled = false,
            int maxRows = 150,
            CancellationToken cancellationToken = default);

        Task<AcademicEventDto?> GetEventByIdAsync(long academicEventId, CancellationToken cancellationToken = default);

        Task<int> UpdateEventStatusAsync(long academicEventId, string newStatus, CancellationToken cancellationToken = default);
    }

    public sealed class SqlAcademicEventRepository : IAcademicEventRepository
    {
        private readonly ISqlHelper _sqlHelper;

        public SqlAcademicEventRepository(ISqlHelper sqlHelper)
        {
            ArgumentNullException.ThrowIfNull(sqlHelper);
            _sqlHelper = sqlHelper;
        }

        public Task<long> UpsertEventAsync(
            UpsertAcademicEventRequest request,
            long? actorUserId,
            string? actorName,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@AcademicEventId", request.AcademicEventId),
                SqlParameterHelper.InputBigInt("@AcademicYearId", request.AcademicYearId),
                SqlParameterHelper.InputBigInt("@DepartmentId", request.DepartmentId),
                SqlParameterHelper.InputString("@Title", request.Title.Trim(), 200),
                SqlParameterHelper.InputString("@EventType", request.EventType.Trim(), 40),
                SqlParameterHelper.InputString("@Description", CommunicationReaderHelpers.NormalizeFilter(request.Description), 2000),
                SqlParameterHelper.InputString("@Venue", CommunicationReaderHelpers.NormalizeFilter(request.Venue), 150),
                SqlParameterHelper.InputDateTime2("@StartDateTimeUtc", request.StartDateTimeUtc),
                SqlParameterHelper.InputDateTime2("@EndDateTimeUtc", request.EndDateTimeUtc),
                SqlParameterHelper.InputBool("@IsAllDay", request.IsAllDay),
                SqlParameterHelper.InputString("@AudienceRoleCode", CommunicationReaderHelpers.NormalizeFilter(request.AudienceRoleCode), 64),
                SqlParameterHelper.InputString("@Status", request.Status.Trim(), 24),
                SqlParameterHelper.InputBigInt("@ActorUserId", actorUserId),
                SqlParameterHelper.InputString("@ActorName", CommunicationReaderHelpers.NormalizeFilter(actorName), 150)
            };

            return _sqlHelper.ExecuteScalarAsync<long>("comm.usp_COM_AcademicEvent_Upsert", parameters, cancellationToken);
        }

        public Task<IReadOnlyList<AcademicEventDto>> ListEventsAsync(
            long? academicYearId = null,
            long? departmentId = null,
            string? eventType = null,
            string? status = null,
            DateTime? fromUtc = null,
            DateTime? toUtc = null,
            string? roleCodesCsv = null,
            bool matchAudience = false,
            bool includeCancelled = false,
            int maxRows = 150,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId),
                SqlParameterHelper.InputBigInt("@DepartmentId", departmentId),
                SqlParameterHelper.InputString("@EventType", CommunicationReaderHelpers.NormalizeFilter(eventType), 40),
                SqlParameterHelper.InputString("@Status", CommunicationReaderHelpers.NormalizeFilter(status), 24),
                SqlParameterHelper.InputDateTime2("@FromUtc", fromUtc),
                SqlParameterHelper.InputDateTime2("@ToUtc", toUtc),
                SqlParameterHelper.InputString("@RoleCodesCsv", CommunicationReaderHelpers.NormalizeFilter(roleCodesCsv), 500),
                SqlParameterHelper.InputBool("@MatchAudience", matchAudience),
                SqlParameterHelper.InputBool("@IncludeCancelled", includeCancelled),
                SqlParameterHelper.InputInt("@MaxRows", maxRows)
            };

            return _sqlHelper.ExecuteReaderAsync("comm.usp_COM_AcademicEvent_List", MapEvent, parameters, cancellationToken);
        }

        public Task<AcademicEventDto?> GetEventByIdAsync(long academicEventId, CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@AcademicEventId", academicEventId)
            };

            return _sqlHelper.ExecuteSingleAsync("comm.usp_COM_AcademicEvent_GetById", MapEvent, parameters, cancellationToken);
        }

        public Task<int> UpdateEventStatusAsync(long academicEventId, string newStatus, CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@AcademicEventId", academicEventId),
                SqlParameterHelper.InputString("@NewStatus", newStatus.Trim(), 24)
            };

            return _sqlHelper.ExecuteScalarAsync<int>("comm.usp_COM_AcademicEvent_UpdateStatus", parameters, cancellationToken);
        }

        private static AcademicEventDto MapEvent(SqlDataReader reader)
        {
            return new AcademicEventDto
            {
                AcademicEventId = reader.GetInt64(reader.GetOrdinal("AcademicEventId")),
                AcademicYearId = CommunicationReaderHelpers.GetNullableInt64(reader, "AcademicYearId"),
                AcademicYearCode = CommunicationReaderHelpers.GetNullableString(reader, "AcademicYearCode"),
                DepartmentId = CommunicationReaderHelpers.GetNullableInt64(reader, "DepartmentId"),
                DepartmentCode = CommunicationReaderHelpers.GetNullableString(reader, "DepartmentCode"),
                DepartmentName = CommunicationReaderHelpers.GetNullableString(reader, "DepartmentName"),
                Title = reader.GetString(reader.GetOrdinal("Title")),
                EventType = reader.GetString(reader.GetOrdinal("EventType")),
                Description = CommunicationReaderHelpers.GetNullableString(reader, "Description"),
                Venue = CommunicationReaderHelpers.GetNullableString(reader, "Venue"),
                StartDateTimeUtc = reader.GetDateTime(reader.GetOrdinal("StartDateTimeUtc")),
                EndDateTimeUtc = reader.GetDateTime(reader.GetOrdinal("EndDateTimeUtc")),
                IsAllDay = reader.GetBoolean(reader.GetOrdinal("IsAllDay")),
                AudienceRoleCode = CommunicationReaderHelpers.GetNullableString(reader, "AudienceRoleCode"),
                Status = reader.GetString(reader.GetOrdinal("Status")),
                CreatedByUserId = CommunicationReaderHelpers.GetNullableInt64(reader, "CreatedByUserId"),
                CreatedByName = CommunicationReaderHelpers.GetNullableString(reader, "CreatedByName"),
                CreatedAtUtc = reader.GetDateTime(reader.GetOrdinal("CreatedAtUtc")),
                UpdatedAtUtc = reader.GetDateTime(reader.GetOrdinal("UpdatedAtUtc"))
            };
        }
    }
}
