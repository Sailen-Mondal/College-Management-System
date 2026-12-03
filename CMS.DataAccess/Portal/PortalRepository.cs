// Author: Anushka
// Date: 2026-12-03
// Purpose: ADO.NET stored procedure repository for Module 13 Student/Parent Portal profile requests.

using CMS.DataAccess.Core;
using CMS.Models.Portal;

namespace CMS.DataAccess.Portal
{
    public interface IPortalRepository
    {
        Task<IReadOnlyList<ProfileUpdateRequestDto>> ListProfileRequestsAsync(long? studentId = null, string? status = null, CancellationToken cancellationToken = default);
        Task<long> CreateProfileRequestAsync(long studentId, long requestedByUserId, SubmitProfileUpdateRequest request, CancellationToken cancellationToken = default);
        Task<int> ReviewProfileRequestAsync(long requestId, string status, long reviewedByUserId, string? remarks, CancellationToken cancellationToken = default);
    }

    public sealed class SqlPortalRepository : IPortalRepository
    {
        private readonly ISqlHelper _sqlHelper;

        public SqlPortalRepository(ISqlHelper sqlHelper)
        {
            ArgumentNullException.ThrowIfNull(sqlHelper);
            _sqlHelper = sqlHelper;
        }

        public Task<IReadOnlyList<ProfileUpdateRequestDto>> ListProfileRequestsAsync(long? studentId = null, string? status = null, CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[sis].[usp_POR_ProfileRequest_List]",
                r => new ProfileUpdateRequestDto
                {
                    RequestId = r.GetInt64(r.GetOrdinal("RequestId")),
                    StudentId = r.GetInt64(r.GetOrdinal("StudentId")),
                    EnrolmentNo = r.GetString(r.GetOrdinal("EnrolmentNo")),
                    StudentName = r.GetString(r.GetOrdinal("StudentName")),
                    RequestedByUserId = r.GetInt64(r.GetOrdinal("RequestedByUserId")),
                    RequestedMobile = r.IsDBNull(r.GetOrdinal("RequestedMobile")) ? null : r.GetString(r.GetOrdinal("RequestedMobile")),
                    RequestedEmail = r.IsDBNull(r.GetOrdinal("RequestedEmail")) ? null : r.GetString(r.GetOrdinal("RequestedEmail")),
                    RequestedAddress = r.IsDBNull(r.GetOrdinal("RequestedAddress")) ? null : r.GetString(r.GetOrdinal("RequestedAddress")),
                    Reason = r.GetString(r.GetOrdinal("Reason")),
                    Status = r.GetString(r.GetOrdinal("Status")),
                    ReviewedByUserId = r.IsDBNull(r.GetOrdinal("ReviewedByUserId")) ? null : r.GetInt64(r.GetOrdinal("ReviewedByUserId")),
                    ReviewerRemarks = r.IsDBNull(r.GetOrdinal("ReviewerRemarks")) ? null : r.GetString(r.GetOrdinal("ReviewerRemarks")),
                    ReviewedAtUtc = r.IsDBNull(r.GetOrdinal("ReviewedAtUtc")) ? null : r.GetDateTime(r.GetOrdinal("ReviewedAtUtc")),
                    CreatedAtUtc = r.GetDateTime(r.GetOrdinal("CreatedAtUtc"))
                },
                new[]
                {
                    SqlParameterHelper.InputBigInt("@StudentId", studentId),
                    SqlParameterHelper.InputString("@Status", status, 24)
                },
                cancellationToken);
        }

        public async Task<long> CreateProfileRequestAsync(long studentId, long requestedByUserId, SubmitProfileUpdateRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteScalarAsync<long>(
                "[sis].[usp_POR_ProfileRequest_Create]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@StudentId", studentId),
                    SqlParameterHelper.InputBigInt("@RequestedByUserId", requestedByUserId),
                    SqlParameterHelper.InputString("@RequestedMobile", request.RequestedMobile, 20),
                    SqlParameterHelper.InputString("@RequestedEmail", request.RequestedEmail, 256),
                    SqlParameterHelper.InputString("@RequestedAddress", request.RequestedAddress, 250),
                    SqlParameterHelper.InputString("@Reason", request.Reason, 300)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public async Task<int> ReviewProfileRequestAsync(long requestId, string status, long reviewedByUserId, string? remarks, CancellationToken cancellationToken = default)
        {
            return await _sqlHelper.ExecuteScalarAsync<int>(
                "[sis].[usp_POR_ProfileRequest_Review]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@RequestId", requestId),
                    SqlParameterHelper.InputString("@Status", status, 24),
                    SqlParameterHelper.InputBigInt("@ReviewedByUserId", reviewedByUserId),
                    SqlParameterHelper.InputString("@ReviewerRemarks", remarks, 250)
                },
                cancellationToken).ConfigureAwait(false);
        }
    }
}
