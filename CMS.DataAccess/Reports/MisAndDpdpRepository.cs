// Author: Anushka
// Date: 2026-12-03
// Purpose: ADO.NET stored procedure repository for Module 14 MIS KPIs, NAAC reports, and DPDP compliance (audit schema).

using CMS.DataAccess.Core;
using CMS.Models.Reports;

namespace CMS.DataAccess.Reports
{
    public interface IMisAndDpdpRepository
    {
        Task<ExecutiveKpiSummaryDto> GetKpiSummaryAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<NaacProgramProfileDto>> GetNaacProgramProfileAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<DpdpConsentRecordDto>> ListConsentsAsync(long? studentId = null, CancellationToken cancellationToken = default);
        Task<long> RecordConsentAsync(RecordDpdpConsentRequest request, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<DpdpErasureRequestDto>> ListErasuresAsync(CancellationToken cancellationToken = default);
        Task<long> ProcessErasureAsync(ExecuteDpdpErasureRequest request, long processedByUserId, CancellationToken cancellationToken = default);
    }

    public sealed class SqlMisAndDpdpRepository : IMisAndDpdpRepository
    {
        private readonly ISqlHelper _sqlHelper;

        public SqlMisAndDpdpRepository(ISqlHelper sqlHelper)
        {
            ArgumentNullException.ThrowIfNull(sqlHelper);
            _sqlHelper = sqlHelper;
        }

        public async Task<ExecutiveKpiSummaryDto> GetKpiSummaryAsync(CancellationToken cancellationToken = default)
        {
            return await _sqlHelper.ExecuteSingleAsync(
                "[audit].[usp_RPT_KpiSummary_Get]",
                r => new ExecutiveKpiSummaryDto
                {
                    ActiveStudents = r.GetInt32(r.GetOrdinal("ActiveStudents")),
                    TotalApplications = r.GetInt32(r.GetOrdinal("TotalApplications")),
                    AdmittedApplications = r.GetInt32(r.GetOrdinal("AdmittedApplications")),
                    ActiveFaculty = r.GetInt32(r.GetOrdinal("ActiveFaculty")),
                    TotalFeeCollectedInr = r.GetDecimal(r.GetOrdinal("TotalFeeCollectedInr")),
                    TotalFeeOutstandingInr = r.GetDecimal(r.GetOrdinal("TotalFeeOutstandingInr")),
                    ActiveLibraryLoans = r.GetInt32(r.GetOrdinal("ActiveLibraryLoans")),
                    ActiveHostelResidents = r.GetInt32(r.GetOrdinal("ActiveHostelResidents")),
                    PublishedResultsCount = r.GetInt32(r.GetOrdinal("PublishedResultsCount"))
                },
                null,
                cancellationToken).ConfigureAwait(false) ?? new ExecutiveKpiSummaryDto();
        }

        public Task<IReadOnlyList<NaacProgramProfileDto>> GetNaacProgramProfileAsync(CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[audit].[usp_RPT_NaacProfile_Get]",
                r => new NaacProgramProfileDto
                {
                    ProgramCode = r.GetString(r.GetOrdinal("ProgramCode")),
                    ProgramName = r.GetString(r.GetOrdinal("ProgramName")),
                    DegreeLevel = r.GetString(r.GetOrdinal("DegreeLevel")),
                    DepartmentCode = r.GetString(r.GetOrdinal("DepartmentCode")),
                    EnrolledStudents = r.GetInt32(r.GetOrdinal("EnrolledStudents")),
                    DepartmentFaculty = r.GetInt32(r.GetOrdinal("DepartmentFaculty")),
                    AdmissionsConverted = r.GetInt32(r.GetOrdinal("AdmissionsConverted"))
                },
                null,
                cancellationToken);
        }

        public Task<IReadOnlyList<DpdpConsentRecordDto>> ListConsentsAsync(long? studentId = null, CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[audit].[usp_DPDP_Consent_List]",
                r => new DpdpConsentRecordDto
                {
                    ConsentId = r.GetInt64(r.GetOrdinal("ConsentId")),
                    StudentId = r.IsDBNull(r.GetOrdinal("StudentId")) ? null : r.GetInt64(r.GetOrdinal("StudentId")),
                    SubjectName = r.GetString(r.GetOrdinal("SubjectName")),
                    ConsentScope = r.GetString(r.GetOrdinal("ConsentScope")),
                    IsGranted = r.GetBoolean(r.GetOrdinal("IsGranted")),
                    IsAdultSelfConsent = r.GetBoolean(r.GetOrdinal("IsAdultSelfConsent")),
                    GuardianName = r.IsDBNull(r.GetOrdinal("GuardianName")) ? null : r.GetString(r.GetOrdinal("GuardianName")),
                    RecordedAtUtc = r.GetDateTime(r.GetOrdinal("RecordedAtUtc"))
                },
                new[] { SqlParameterHelper.InputBigInt("@StudentId", studentId) },
                cancellationToken);
        }

        public async Task<long> RecordConsentAsync(RecordDpdpConsentRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteScalarAsync<long>(
                "[audit].[usp_DPDP_Consent_Record]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@StudentId", request.StudentId),
                    SqlParameterHelper.InputString("@SubjectName", request.SubjectName, 150),
                    SqlParameterHelper.InputString("@ConsentScope", request.ConsentScope, 64),
                    SqlParameterHelper.InputBool("@IsGranted", request.IsGranted),
                    SqlParameterHelper.InputBool("@IsAdultSelfConsent", request.IsAdultSelfConsent),
                    SqlParameterHelper.InputString("@GuardianName", request.GuardianName, 150)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public Task<IReadOnlyList<DpdpErasureRequestDto>> ListErasuresAsync(CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[audit].[usp_DPDP_Erasure_List]",
                r => new DpdpErasureRequestDto
                {
                    ErasureRequestId = r.GetInt64(r.GetOrdinal("ErasureRequestId")),
                    StudentId = r.GetInt64(r.GetOrdinal("StudentId")),
                    EnrolmentNo = r.GetString(r.GetOrdinal("EnrolmentNo")),
                    Reason = r.GetString(r.GetOrdinal("Reason")),
                    Status = r.GetString(r.GetOrdinal("Status")),
                    ProcessedByUserId = r.IsDBNull(r.GetOrdinal("ProcessedByUserId")) ? null : r.GetInt64(r.GetOrdinal("ProcessedByUserId")),
                    ProcessedAtUtc = r.IsDBNull(r.GetOrdinal("ProcessedAtUtc")) ? null : r.GetDateTime(r.GetOrdinal("ProcessedAtUtc")),
                    CreatedAtUtc = r.GetDateTime(r.GetOrdinal("CreatedAtUtc"))
                },
                null,
                cancellationToken);
        }

        public async Task<long> ProcessErasureAsync(ExecuteDpdpErasureRequest request, long processedByUserId, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteScalarAsync<long>(
                "[audit].[usp_DPDP_Erasure_Process]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@StudentId", request.StudentId),
                    SqlParameterHelper.InputString("@Reason", request.Reason, 300),
                    SqlParameterHelper.InputBigInt("@ProcessedByUserId", processedByUserId)
                },
                cancellationToken).ConfigureAwait(false);
        }
    }
}
