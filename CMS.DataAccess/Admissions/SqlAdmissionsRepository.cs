// Author: Anushka
// Date: 2026-12-03
// Purpose: ADO.NET stored procedure repository for Module 03 Admissions (adm schema).

using System.Data;
using CMS.DataAccess.Core;
using CMS.Models.Admissions;

namespace CMS.DataAccess.Admissions
{
    public sealed class SqlAdmissionsRepository : IAdmissionsRepository
    {
        private readonly ISqlHelper _sqlHelper;

        public SqlAdmissionsRepository(ISqlHelper sqlHelper)
        {
            ArgumentNullException.ThrowIfNull(sqlHelper);
            _sqlHelper = sqlHelper;
        }

        public Task<IReadOnlyList<AdmissionCycleDto>> ListCyclesAsync(long? academicYearId = null, bool? activeOnly = true, CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[adm].[usp_ADM_Cycle_List]",
                r => new AdmissionCycleDto
                {
                    CycleId = r.GetInt64(r.GetOrdinal("CycleId")),
                    AcademicYearId = r.GetInt64(r.GetOrdinal("AcademicYearId")),
                    YearCode = r.GetString(r.GetOrdinal("YearCode")),
                    ProgramId = r.GetInt64(r.GetOrdinal("ProgramId")),
                    ProgramCode = r.GetString(r.GetOrdinal("ProgramCode")),
                    ProgramName = r.GetString(r.GetOrdinal("ProgramName")),
                    CycleCode = r.GetString(r.GetOrdinal("CycleCode")),
                    Title = r.GetString(r.GetOrdinal("Title")),
                    OpenDate = r.GetDateTime(r.GetOrdinal("OpenDate")),
                    CloseDate = r.GetDateTime(r.GetOrdinal("CloseDate")),
                    ApplicationFeeInr = r.GetDecimal(r.GetOrdinal("ApplicationFeeInr")),
                    TotalIntake = r.GetInt32(r.GetOrdinal("TotalIntake")),
                    GeneralSeats = r.GetInt32(r.GetOrdinal("GeneralSeats")),
                    ObcNclSeats = r.GetInt32(r.GetOrdinal("ObcNclSeats")),
                    ScSeats = r.GetInt32(r.GetOrdinal("ScSeats")),
                    StSeats = r.GetInt32(r.GetOrdinal("StSeats")),
                    EwsSeats = r.GetInt32(r.GetOrdinal("EwsSeats")),
                    IsActive = r.GetBoolean(r.GetOrdinal("IsActive"))
                },
                new[]
                {
                    SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId),
                    SqlParameterHelper.InputBool("@ActiveOnly", activeOnly)
                },
                cancellationToken);
        }

        public async Task<long> UpsertCycleAsync(UpsertAdmissionCycleRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteScalarAsync<long>(
                "[adm].[usp_ADM_Cycle_Upsert]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@CycleId", request.CycleId),
                    SqlParameterHelper.InputBigInt("@AcademicYearId", request.AcademicYearId),
                    SqlParameterHelper.InputBigInt("@ProgramId", request.ProgramId),
                    SqlParameterHelper.InputString("@CycleCode", request.CycleCode, 32),
                    SqlParameterHelper.InputString("@Title", request.Title, 150),
                    SqlParameterHelper.Input("@OpenDate", SqlDbType.Date, request.OpenDate.Date),
                    SqlParameterHelper.Input("@CloseDate", SqlDbType.Date, request.CloseDate.Date),
                    SqlParameterHelper.Input("@ApplicationFeeInr", SqlDbType.Decimal, request.ApplicationFeeInr),
                    SqlParameterHelper.InputInt("@TotalIntake", request.TotalIntake),
                    SqlParameterHelper.InputInt("@GeneralSeats", request.GeneralSeats),
                    SqlParameterHelper.InputInt("@ObcNclSeats", request.ObcNclSeats),
                    SqlParameterHelper.InputInt("@ScSeats", request.ScSeats),
                    SqlParameterHelper.InputInt("@StSeats", request.StSeats),
                    SqlParameterHelper.InputInt("@EwsSeats", request.EwsSeats),
                    SqlParameterHelper.InputBool("@IsActive", request.IsActive)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public Task<IReadOnlyList<AdmissionApplicationDto>> ListApplicationsAsync(long? cycleId = null, long? programId = null, string? scrutinyStatus = null, string? category = null, string? searchTerm = null, CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[adm].[usp_ADM_Application_List]",
                MapApplication,
                new[]
                {
                    SqlParameterHelper.InputBigInt("@CycleId", cycleId),
                    SqlParameterHelper.InputBigInt("@ProgramId", programId),
                    SqlParameterHelper.InputString("@ScrutinyStatus", scrutinyStatus, 24),
                    SqlParameterHelper.InputString("@Category", category, 24),
                    SqlParameterHelper.InputString("@SearchTerm", searchTerm, 150)
                },
                cancellationToken);
        }

        public Task<AdmissionApplicationDto?> GetApplicationAsync(long? applicationId = null, string? applicationNo = null, string? mobile = null, CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteSingleAsync(
                "[adm].[usp_ADM_Application_GetByNoOrId]",
                MapApplication,
                new[]
                {
                    SqlParameterHelper.InputBigInt("@ApplicationId", applicationId),
                    SqlParameterHelper.InputString("@ApplicationNo", applicationNo, 32),
                    SqlParameterHelper.InputString("@Mobile", mobile, 20)
                },
                cancellationToken);
        }

        public async Task<SubmitApplicationResultDto> SubmitApplicationAsync(SubmitApplicationRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteSingleAsync(
                "[adm].[usp_ADM_Application_Submit]",
                r => new SubmitApplicationResultDto
                {
                    ResultCode = r.GetInt32(r.GetOrdinal("ResultCode")),
                    ResultMessage = r.GetString(r.GetOrdinal("ResultMessage")),
                    ApplicationId = r.IsDBNull(r.GetOrdinal("ApplicationId")) ? null : r.GetInt64(r.GetOrdinal("ApplicationId")),
                    ApplicationNo = r.IsDBNull(r.GetOrdinal("ApplicationNo")) ? null : r.GetString(r.GetOrdinal("ApplicationNo"))
                },
                new[]
                {
                    SqlParameterHelper.InputBigInt("@CycleId", request.CycleId),
                    SqlParameterHelper.InputString("@FullName", request.FullName, 150),
                    SqlParameterHelper.Input("@DateOfBirth", SqlDbType.Date, request.DateOfBirth.Date),
                    SqlParameterHelper.InputString("@Gender", request.Gender, 16),
                    SqlParameterHelper.InputString("@Category", request.Category, 24),
                    SqlParameterHelper.InputBool("@IsPwD", request.IsPwD),
                    SqlParameterHelper.InputString("@Email", request.Email, 256),
                    SqlParameterHelper.InputString("@Mobile", request.Mobile, 20),
                    SqlParameterHelper.InputString("@GuardianName", request.GuardianName, 150),
                    SqlParameterHelper.InputString("@GuardianMobile", request.GuardianMobile, 20),
                    SqlParameterHelper.InputString("@AddressLine", request.AddressLine, 250),
                    SqlParameterHelper.InputString("@City", request.City, 80),
                    SqlParameterHelper.InputString("@State", request.State, 80),
                    SqlParameterHelper.Input("@TwelfthPercent", SqlDbType.Decimal, request.TwelfthPercent),
                    SqlParameterHelper.Input("@EntranceScore", SqlDbType.Decimal, request.EntranceScore)
                },
                cancellationToken).ConfigureAwait(false) ?? new SubmitApplicationResultDto { ResultCode = -1, ResultMessage = "No response from submit SP." };
        }

        public async Task<int> RecordPaymentAsync(long applicationId, string paymentReference, CancellationToken cancellationToken = default)
        {
            return await _sqlHelper.ExecuteScalarAsync<int>(
                "[adm].[usp_ADM_Application_RecordPayment]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@ApplicationId", applicationId),
                    SqlParameterHelper.InputString("@PaymentReference", paymentReference, 64)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public async Task<long> AttachDocumentAsync(long applicationId, string documentType, string originalFileName, string storageKey, string contentType, long sizeBytes, string sha256Hex, string scanStatus, CancellationToken cancellationToken = default)
        {
            return await _sqlHelper.ExecuteScalarAsync<long>(
                "[adm].[usp_ADM_Application_AttachDocument]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@ApplicationId", applicationId),
                    SqlParameterHelper.InputString("@DocumentType", documentType, 32),
                    SqlParameterHelper.InputString("@OriginalFileName", originalFileName, 200),
                    SqlParameterHelper.InputString("@StorageKey", storageKey, 260),
                    SqlParameterHelper.InputString("@ContentType", contentType, 100),
                    SqlParameterHelper.InputBigInt("@SizeBytes", sizeBytes),
                    SqlParameterHelper.InputString("@Sha256Hex", sha256Hex, 64),
                    SqlParameterHelper.InputString("@ScanStatus", scanStatus, 24)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public async Task<int> UpdateStageAsync(long applicationId, string toStatus, string? remarks, long? actorUserId, long? enrolledStudentId = null, string? enrolmentNo = null, CancellationToken cancellationToken = default)
        {
            return await _sqlHelper.ExecuteScalarAsync<int>(
                "[adm].[usp_ADM_Application_UpdateStage]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@ApplicationId", applicationId),
                    SqlParameterHelper.InputString("@ToStatus", toStatus, 24),
                    SqlParameterHelper.InputString("@Remarks", remarks, 300),
                    SqlParameterHelper.InputBigInt("@ActorUserId", actorUserId),
                    SqlParameterHelper.InputBigInt("@EnrolledStudentId", enrolledStudentId),
                    SqlParameterHelper.InputString("@EnrolmentNo", enrolmentNo, 32)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public async Task<int> SaveMeritSlotAsync(long applicationId, int meritRank, string allocatedCategory, bool shortlist, long? actorUserId, CancellationToken cancellationToken = default)
        {
            return await _sqlHelper.ExecuteScalarAsync<int>(
                "[adm].[usp_ADM_MeritList_SaveSlot]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@ApplicationId", applicationId),
                    SqlParameterHelper.InputInt("@MeritRank", meritRank),
                    SqlParameterHelper.InputString("@AllocatedCategory", allocatedCategory, 24),
                    SqlParameterHelper.InputBool("@Shortlist", shortlist),
                    SqlParameterHelper.InputBigInt("@ActorUserId", actorUserId)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public Task<IReadOnlyList<AdmissionAnalyticsItemDto>> GetAnalyticsSummaryAsync(long? academicYearId = null, CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[adm].[usp_ADM_Analytics_GetSummary]",
                r => new AdmissionAnalyticsItemDto
                {
                    CycleId = r.GetInt64(r.GetOrdinal("CycleId")),
                    CycleCode = r.GetString(r.GetOrdinal("CycleCode")),
                    ProgramCode = r.GetString(r.GetOrdinal("ProgramCode")),
                    Category = r.GetString(r.GetOrdinal("Category")),
                    TotalApplications = r.GetInt32(r.GetOrdinal("TotalApplications")),
                    PaidCount = r.GetInt32(r.GetOrdinal("PaidCount")),
                    VerifiedCount = r.GetInt32(r.GetOrdinal("VerifiedCount")),
                    ShortlistedCount = r.GetInt32(r.GetOrdinal("ShortlistedCount")),
                    AdmittedCount = r.GetInt32(r.GetOrdinal("AdmittedCount")),
                    RejectedCount = r.GetInt32(r.GetOrdinal("RejectedCount"))
                },
                new[] { SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId) },
                cancellationToken);
        }

        private static AdmissionApplicationDto MapApplication(IDataRecord r) => new()
        {
            ApplicationId = r.GetInt64(r.GetOrdinal("ApplicationId")),
            ApplicationNo = r.GetString(r.GetOrdinal("ApplicationNo")),
            CycleId = r.GetInt64(r.GetOrdinal("CycleId")),
            CycleCode = r.GetString(r.GetOrdinal("CycleCode")),
            ProgramId = r.GetInt64(r.GetOrdinal("ProgramId")),
            ProgramCode = r.GetString(r.GetOrdinal("ProgramCode")),
            ProgramName = r.GetString(r.GetOrdinal("ProgramName")),
            AcademicYearId = r.GetInt64(r.GetOrdinal("AcademicYearId")),
            FullName = r.GetString(r.GetOrdinal("FullName")),
            DateOfBirth = r.GetDateTime(r.GetOrdinal("DateOfBirth")),
            Gender = r.GetString(r.GetOrdinal("Gender")),
            Category = r.GetString(r.GetOrdinal("Category")),
            IsPwD = r.GetBoolean(r.GetOrdinal("IsPwD")),
            Email = r.GetString(r.GetOrdinal("Email")),
            Mobile = r.GetString(r.GetOrdinal("Mobile")),
            City = r.IsDBNull(r.GetOrdinal("City")) ? null : r.GetString(r.GetOrdinal("City")),
            State = r.IsDBNull(r.GetOrdinal("State")) ? null : r.GetString(r.GetOrdinal("State")),
            TwelfthPercent = r.GetDecimal(r.GetOrdinal("TwelfthPercent")),
            EntranceScore = r.GetDecimal(r.GetOrdinal("EntranceScore")),
            MeritIndexScore = r.GetDecimal(r.GetOrdinal("MeritIndexScore")),
            PaymentStatus = r.GetString(r.GetOrdinal("PaymentStatus")),
            PaymentReference = r.IsDBNull(r.GetOrdinal("PaymentReference")) ? null : r.GetString(r.GetOrdinal("PaymentReference")),
            FeePaidAtUtc = r.IsDBNull(r.GetOrdinal("FeePaidAtUtc")) ? null : r.GetDateTime(r.GetOrdinal("FeePaidAtUtc")),
            ScrutinyStatus = r.GetString(r.GetOrdinal("ScrutinyStatus")),
            AllocatedCategory = r.IsDBNull(r.GetOrdinal("AllocatedCategory")) ? null : r.GetString(r.GetOrdinal("AllocatedCategory")),
            MeritRank = r.IsDBNull(r.GetOrdinal("MeritRank")) ? null : r.GetInt32(r.GetOrdinal("MeritRank")),
            EnrolledStudentId = r.IsDBNull(r.GetOrdinal("EnrolledStudentId")) ? null : r.GetInt64(r.GetOrdinal("EnrolledStudentId")),
            EnrolmentNo = r.IsDBNull(r.GetOrdinal("EnrolmentNo")) ? null : r.GetString(r.GetOrdinal("EnrolmentNo")),
            RejectionReason = r.IsDBNull(r.GetOrdinal("RejectionReason")) ? null : r.GetString(r.GetOrdinal("RejectionReason")),
            SubmittedAtUtc = r.GetDateTime(r.GetOrdinal("SubmittedAtUtc"))
        };
    }
}
