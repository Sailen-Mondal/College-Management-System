// Author: Anushka
// Date: 2026-12-03
// Purpose: ADO.NET repository executing comm.usp_COM_HelpdeskTicket* stored procedures for Helpdesk & Grievance Tickets (FR-COM-04).

using CMS.DataAccess.Core;
using CMS.Models.Communication;
using Microsoft.Data.SqlClient;

namespace CMS.DataAccess.Communication
{
    public interface IHelpdeskRepository
    {
        Task<long> CreateTicketAsync(
            long raisedByUserId,
            string raisedByName,
            string raisedByRole,
            CreateHelpdeskTicketRequest request,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<HelpdeskTicketDto>> ListTicketsAsync(
            string? status = null,
            string? category = null,
            string? priority = null,
            long? departmentId = null,
            long? raisedByUserId = null,
            long? assignedToUserId = null,
            long? scopeUserId = null,
            long? scopeDepartmentId = null,
            long? actorUserId = null,
            string? searchTerm = null,
            int maxRows = 100,
            CancellationToken cancellationToken = default);

        Task<HelpdeskTicketDto?> GetTicketByIdAsync(long ticketId, CancellationToken cancellationToken = default);

        Task<int> UpdateTicketStatusAsync(
            long ticketId,
            string newStatus,
            long? assignedToUserId,
            string? assignedToName,
            string? resolutionNotes,
            CancellationToken cancellationToken = default);

        Task<long> AddCommentAsync(
            long ticketId,
            long authorUserId,
            string authorName,
            string authorRole,
            string commentText,
            bool isInternalNote,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<HelpdeskTicketCommentDto>> ListCommentsAsync(
            long ticketId,
            bool includeInternal,
            CancellationToken cancellationToken = default);
    }

    public sealed class SqlHelpdeskRepository : IHelpdeskRepository
    {
        private readonly ISqlHelper _sqlHelper;

        public SqlHelpdeskRepository(ISqlHelper sqlHelper)
        {
            ArgumentNullException.ThrowIfNull(sqlHelper);
            _sqlHelper = sqlHelper;
        }

        public Task<long> CreateTicketAsync(
            long raisedByUserId,
            string raisedByName,
            string raisedByRole,
            CreateHelpdeskTicketRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@RaisedByUserId", raisedByUserId),
                SqlParameterHelper.InputString("@RaisedByName", raisedByName.Trim(), 150),
                SqlParameterHelper.InputString("@RaisedByRole", raisedByRole.Trim(), 64),
                SqlParameterHelper.InputBigInt("@DepartmentId", request.DepartmentId),
                SqlParameterHelper.InputString("@Category", request.Category.Trim(), 40),
                SqlParameterHelper.InputString("@Priority", request.Priority.Trim(), 20),
                SqlParameterHelper.InputString("@Subject", request.Subject.Trim(), 200),
                SqlParameterHelper.InputString("@Description", request.Description.Trim())
            };

            return _sqlHelper.ExecuteScalarAsync<long>("comm.usp_COM_HelpdeskTicket_Create", parameters, cancellationToken);
        }

        public Task<IReadOnlyList<HelpdeskTicketDto>> ListTicketsAsync(
            string? status = null,
            string? category = null,
            string? priority = null,
            long? departmentId = null,
            long? raisedByUserId = null,
            long? assignedToUserId = null,
            long? scopeUserId = null,
            long? scopeDepartmentId = null,
            long? actorUserId = null,
            string? searchTerm = null,
            int maxRows = 100,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputString("@Status", CommunicationReaderHelpers.NormalizeFilter(status), 24),
                SqlParameterHelper.InputString("@Category", CommunicationReaderHelpers.NormalizeFilter(category), 40),
                SqlParameterHelper.InputString("@Priority", CommunicationReaderHelpers.NormalizeFilter(priority), 20),
                SqlParameterHelper.InputBigInt("@DepartmentId", departmentId),
                SqlParameterHelper.InputBigInt("@RaisedByUserId", raisedByUserId),
                SqlParameterHelper.InputBigInt("@AssignedToUserId", assignedToUserId),
                SqlParameterHelper.InputBigInt("@ScopeUserId", scopeUserId),
                SqlParameterHelper.InputBigInt("@ScopeDepartmentId", scopeDepartmentId),
                SqlParameterHelper.InputBigInt("@ActorUserId", actorUserId),
                SqlParameterHelper.InputString("@SearchTerm", CommunicationReaderHelpers.NormalizeFilter(searchTerm), 150),
                SqlParameterHelper.InputInt("@MaxRows", maxRows)
            };

            return _sqlHelper.ExecuteReaderAsync("comm.usp_COM_HelpdeskTicket_List", MapTicket, parameters, cancellationToken);
        }

        public Task<HelpdeskTicketDto?> GetTicketByIdAsync(long ticketId, CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@TicketId", ticketId)
            };

            return _sqlHelper.ExecuteSingleAsync("comm.usp_COM_HelpdeskTicket_GetById", MapTicket, parameters, cancellationToken);
        }

        public Task<int> UpdateTicketStatusAsync(
            long ticketId,
            string newStatus,
            long? assignedToUserId,
            string? assignedToName,
            string? resolutionNotes,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@TicketId", ticketId),
                SqlParameterHelper.InputString("@NewStatus", newStatus.Trim(), 24),
                SqlParameterHelper.InputBigInt("@AssignedToUserId", assignedToUserId),
                SqlParameterHelper.InputString("@AssignedToName", CommunicationReaderHelpers.NormalizeFilter(assignedToName), 150),
                SqlParameterHelper.InputString("@ResolutionNotes", CommunicationReaderHelpers.NormalizeFilter(resolutionNotes), 1000)
            };

            return _sqlHelper.ExecuteScalarAsync<int>("comm.usp_COM_HelpdeskTicket_UpdateStatus", parameters, cancellationToken);
        }

        public Task<long> AddCommentAsync(
            long ticketId,
            long authorUserId,
            string authorName,
            string authorRole,
            string commentText,
            bool isInternalNote,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@TicketId", ticketId),
                SqlParameterHelper.InputBigInt("@AuthorUserId", authorUserId),
                SqlParameterHelper.InputString("@AuthorName", authorName.Trim(), 150),
                SqlParameterHelper.InputString("@AuthorRole", authorRole.Trim(), 64),
                SqlParameterHelper.InputString("@CommentText", commentText.Trim(), 2000),
                SqlParameterHelper.InputBool("@IsInternalNote", isInternalNote)
            };

            return _sqlHelper.ExecuteScalarAsync<long>("comm.usp_COM_HelpdeskTicketComment_Add", parameters, cancellationToken);
        }

        public Task<IReadOnlyList<HelpdeskTicketCommentDto>> ListCommentsAsync(
            long ticketId,
            bool includeInternal,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@TicketId", ticketId),
                SqlParameterHelper.InputBool("@IncludeInternal", includeInternal)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "comm.usp_COM_HelpdeskTicketComment_List",
                static reader => new HelpdeskTicketCommentDto
                {
                    CommentId = reader.GetInt64(reader.GetOrdinal("CommentId")),
                    TicketId = reader.GetInt64(reader.GetOrdinal("TicketId")),
                    AuthorUserId = reader.GetInt64(reader.GetOrdinal("AuthorUserId")),
                    AuthorName = reader.GetString(reader.GetOrdinal("AuthorName")),
                    AuthorRole = reader.GetString(reader.GetOrdinal("AuthorRole")),
                    CommentText = reader.GetString(reader.GetOrdinal("CommentText")),
                    IsInternalNote = reader.GetBoolean(reader.GetOrdinal("IsInternalNote")),
                    CreatedAtUtc = reader.GetDateTime(reader.GetOrdinal("CreatedAtUtc"))
                },
                parameters,
                cancellationToken);
        }

        private static HelpdeskTicketDto MapTicket(SqlDataReader reader)
        {
            return new HelpdeskTicketDto
            {
                TicketId = reader.GetInt64(reader.GetOrdinal("TicketId")),
                TicketNumber = reader.GetString(reader.GetOrdinal("TicketNumber")),
                RaisedByUserId = reader.GetInt64(reader.GetOrdinal("RaisedByUserId")),
                RaisedByName = reader.GetString(reader.GetOrdinal("RaisedByName")),
                RaisedByRole = reader.GetString(reader.GetOrdinal("RaisedByRole")),
                DepartmentId = CommunicationReaderHelpers.GetNullableInt64(reader, "DepartmentId"),
                DepartmentCode = CommunicationReaderHelpers.GetNullableString(reader, "DepartmentCode"),
                DepartmentName = CommunicationReaderHelpers.GetNullableString(reader, "DepartmentName"),
                Category = reader.GetString(reader.GetOrdinal("Category")),
                Priority = reader.GetString(reader.GetOrdinal("Priority")),
                Subject = reader.GetString(reader.GetOrdinal("Subject")),
                Description = reader.GetString(reader.GetOrdinal("Description")),
                Status = reader.GetString(reader.GetOrdinal("Status")),
                AssignedToUserId = CommunicationReaderHelpers.GetNullableInt64(reader, "AssignedToUserId"),
                AssignedToName = CommunicationReaderHelpers.GetNullableString(reader, "AssignedToName"),
                ResolutionNotes = CommunicationReaderHelpers.GetNullableString(reader, "ResolutionNotes"),
                ResolvedAtUtc = CommunicationReaderHelpers.GetNullableDateTime(reader, "ResolvedAtUtc"),
                ClosedAtUtc = CommunicationReaderHelpers.GetNullableDateTime(reader, "ClosedAtUtc"),
                CreatedAtUtc = reader.GetDateTime(reader.GetOrdinal("CreatedAtUtc")),
                UpdatedAtUtc = reader.GetDateTime(reader.GetOrdinal("UpdatedAtUtc")),
                CommentCount = reader.GetInt32(reader.GetOrdinal("CommentCount"))
            };
        }
    }
}
