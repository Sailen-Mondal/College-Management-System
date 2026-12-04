// Author: Anushka
// Date: 2026-12-03
// Purpose: ADO.NET stored procedure repository for Module 09 Fees and Finance (fee schema).

using System.Data;
using CMS.DataAccess.Core;
using CMS.Models.Common;
using CMS.Models.Fees;

namespace CMS.DataAccess.Fees
{
    public sealed class SqlFeeRepository : IFeeRepository
    {
        private readonly ISqlHelper _sqlHelper;

        public SqlFeeRepository(ISqlHelper sqlHelper)
        {
            ArgumentNullException.ThrowIfNull(sqlHelper);
            _sqlHelper = sqlHelper;
        }

        public Task<IReadOnlyList<FeeStructureDto>> ListStructuresAsync(long? academicYearId = null, long? programId = null, CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[fee].[usp_FEE_Structure_List]",
                r => new FeeStructureDto
                {
                    StructureId = r.GetInt64(r.GetOrdinal("StructureId")),
                    AcademicYearId = r.GetInt64(r.GetOrdinal("AcademicYearId")),
                    YearCode = r.GetString(r.GetOrdinal("YearCode")),
                    ProgramId = r.GetInt64(r.GetOrdinal("ProgramId")),
                    ProgramCode = r.GetString(r.GetOrdinal("ProgramCode")),
                    SemesterNumber = r.GetInt32(r.GetOrdinal("SemesterNumber")),
                    FeeCategory = r.GetString(r.GetOrdinal("FeeCategory")),
                    FeeHeadCode = r.GetString(r.GetOrdinal("FeeHeadCode")),
                    FeeHeadName = r.GetString(r.GetOrdinal("FeeHeadName")),
                    AmountInr = r.GetDecimal(r.GetOrdinal("AmountInr")),
                    InstallmentsAllowed = r.GetInt32(r.GetOrdinal("InstallmentsAllowed")),
                    DueDate = r.GetDateTime(r.GetOrdinal("DueDate")),
                    LateFinePerDayInr = r.GetDecimal(r.GetOrdinal("LateFinePerDayInr")),
                    IsActive = r.GetBoolean(r.GetOrdinal("IsActive"))
                },
                new[]
                {
                    SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId),
                    SqlParameterHelper.InputBigInt("@ProgramId", programId)
                },
                cancellationToken);
        }

        public async Task<long> UpsertStructureAsync(UpsertFeeStructureRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteScalarAsync<long>(
                "[fee].[usp_FEE_Structure_Upsert]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@StructureId", request.StructureId),
                    SqlParameterHelper.InputBigInt("@AcademicYearId", request.AcademicYearId),
                    SqlParameterHelper.InputBigInt("@ProgramId", request.ProgramId),
                    SqlParameterHelper.InputInt("@SemesterNumber", request.SemesterNumber),
                    SqlParameterHelper.InputString("@FeeCategory", request.FeeCategory, 32),
                    SqlParameterHelper.InputString("@FeeHeadCode", request.FeeHeadCode, 32),
                    SqlParameterHelper.InputString("@FeeHeadName", request.FeeHeadName, 150),
                    SqlParameterHelper.Input("@AmountInr", SqlDbType.Decimal, request.AmountInr),
                    SqlParameterHelper.InputInt("@InstallmentsAllowed", request.InstallmentsAllowed),
                    SqlParameterHelper.Input("@DueDate", SqlDbType.Date, request.DueDate.Date),
                    SqlParameterHelper.Input("@LateFinePerDayInr", SqlDbType.Decimal, request.LateFinePerDayInr),
                    SqlParameterHelper.InputBool("@IsActive", request.IsActive)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public Task<IReadOnlyList<StudentFeeDemandDto>> ListDemandsAsync(long? academicYearId = null, long? studentId = null, string? demandStatus = null, bool overdueOnly = false, CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[fee].[usp_FEE_Demand_List]",
                r => new StudentFeeDemandDto
                {
                    DemandId = r.GetInt64(r.GetOrdinal("DemandId")),
                    DemandNo = r.GetString(r.GetOrdinal("DemandNo")),
                    AcademicYearId = r.GetInt64(r.GetOrdinal("AcademicYearId")),
                    SemesterNumber = r.GetInt32(r.GetOrdinal("SemesterNumber")),
                    StudentId = r.GetInt64(r.GetOrdinal("StudentId")),
                    EnrolmentNo = r.GetString(r.GetOrdinal("EnrolmentNo")),
                    StudentName = r.GetString(r.GetOrdinal("StudentName")),
                    FeeCategory = r.GetString(r.GetOrdinal("FeeCategory")),
                    FeeHeadCode = r.GetString(r.GetOrdinal("FeeHeadCode")),
                    SourceModule = r.GetString(r.GetOrdinal("SourceModule")),
                    SourceRecordId = r.IsDBNull(r.GetOrdinal("SourceRecordId")) ? null : r.GetInt64(r.GetOrdinal("SourceRecordId")),
                    Description = r.GetString(r.GetOrdinal("Description")),
                    AmountInr = r.GetDecimal(r.GetOrdinal("AmountInr")),
                    ConcessionAmountInr = r.GetDecimal(r.GetOrdinal("ConcessionAmountInr")),
                    PaidAmountInr = r.GetDecimal(r.GetOrdinal("PaidAmountInr")),
                    BalanceInr = r.GetDecimal(r.GetOrdinal("BalanceInr")),
                    DueDate = r.GetDateTime(r.GetOrdinal("DueDate")),
                    DemandStatus = r.GetString(r.GetOrdinal("DemandStatus")),
                    CreatedAtUtc = r.GetDateTime(r.GetOrdinal("CreatedAtUtc"))
                },
                new[]
                {
                    SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId),
                    SqlParameterHelper.InputBigInt("@StudentId", studentId),
                    SqlParameterHelper.InputString("@DemandStatus", demandStatus, 24),
                    SqlParameterHelper.InputBool("@OverdueOnly", overdueOnly)
                },
                cancellationToken);
        }

        public async Task<int> GenerateTermDemandsAsync(GenerateTermDemandsRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteScalarAsync<int>(
                "[fee].[usp_FEE_Demand_GenerateForTerm]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@AcademicYearId", request.AcademicYearId),
                    SqlParameterHelper.InputBigInt("@ProgramId", request.ProgramId),
                    SqlParameterHelper.InputInt("@SemesterNumber", request.SemesterNumber)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public async Task<ServiceFeeDemandResult> CreateDemandFromServiceAsync(ServiceFeeDemandRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteSingleAsync(
                "[fee].[usp_FEE_StudentDemand_CreateFromService]",
                r => new ServiceFeeDemandResult
                {
                    DemandId = r.GetInt64(r.GetOrdinal("DemandId")),
                    DemandNo = r.GetString(r.GetOrdinal("DemandNo"))
                },
                new[]
                {
                    SqlParameterHelper.InputBigInt("@StudentId", request.StudentId),
                    SqlParameterHelper.InputBigInt("@AcademicYearId", request.AcademicYearId),
                    SqlParameterHelper.InputInt("@SemesterNumber", request.SemesterNumber),
                    SqlParameterHelper.InputString("@SourceModule", request.SourceModule, 32),
                    SqlParameterHelper.InputBigInt("@SourceRecordId", request.SourceRecordId),
                    SqlParameterHelper.InputString("@FeeHeadCode", request.FeeHeadCode, 32),
                    SqlParameterHelper.InputString("@Description", request.Description, 250),
                    SqlParameterHelper.Input("@AmountInr", SqlDbType.Decimal, request.AmountInr),
                    SqlParameterHelper.Input("@DueDate", SqlDbType.Date, request.DueDate.Date)
                },
                cancellationToken).ConfigureAwait(false) ?? new ServiceFeeDemandResult();
        }

        public async Task<FeeDuesEligibilityResult> CheckStudentEligibilityAsync(long studentId, long? academicYearId = null, CancellationToken cancellationToken = default)
        {
            return await _sqlHelper.ExecuteSingleAsync(
                "[fee].[usp_FEE_StudentEligibility_GetStatus]",
                r => new FeeDuesEligibilityResult
                {
                    StudentId = r.GetInt64(r.GetOrdinal("StudentId")),
                    IsCleared = r.GetBoolean(r.GetOrdinal("IsCleared")),
                    OutstandingAmountInr = r.GetDecimal(r.GetOrdinal("OutstandingAmountInr")),
                    HasUnclearedCheque = r.GetBoolean(r.GetOrdinal("HasUnclearedCheque")),
                    Reason = r.GetString(r.GetOrdinal("Reason"))
                },
                new[]
                {
                    SqlParameterHelper.InputBigInt("@StudentId", studentId),
                    SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId)
                },
                cancellationToken).ConfigureAwait(false) ?? new FeeDuesEligibilityResult { StudentId = studentId, IsCleared = true };
        }

        public Task<IReadOnlyList<FeeConcessionDto>> ListConcessionsAsync(long? studentId = null, string? status = null, CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[fee].[usp_FEE_Concession_List]",
                r => new FeeConcessionDto
                {
                    ConcessionId = r.GetInt64(r.GetOrdinal("ConcessionId")),
                    DemandId = r.GetInt64(r.GetOrdinal("DemandId")),
                    DemandNo = r.GetString(r.GetOrdinal("DemandNo")),
                    StudentId = r.GetInt64(r.GetOrdinal("StudentId")),
                    EnrolmentNo = r.GetString(r.GetOrdinal("EnrolmentNo")),
                    StudentName = r.GetString(r.GetOrdinal("StudentName")),
                    ConcessionType = r.GetString(r.GetOrdinal("ConcessionType")),
                    AmountInr = r.GetDecimal(r.GetOrdinal("AmountInr")),
                    Reason = r.GetString(r.GetOrdinal("Reason")),
                    Status = r.GetString(r.GetOrdinal("Status")),
                    ReviewedByUserId = r.IsDBNull(r.GetOrdinal("ReviewedByUserId")) ? null : r.GetInt64(r.GetOrdinal("ReviewedByUserId")),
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

        public async Task<long> CreateConcessionAsync(CreateConcessionRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteScalarAsync<long>(
                "[fee].[usp_FEE_Concession_Create]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@DemandId", request.DemandId),
                    SqlParameterHelper.InputString("@ConcessionType", request.ConcessionType, 32),
                    SqlParameterHelper.Input("@AmountInr", SqlDbType.Decimal, request.AmountInr),
                    SqlParameterHelper.InputString("@Reason", request.Reason, 300)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public async Task<int> ReviewConcessionAsync(long concessionId, string status, long reviewedByUserId, CancellationToken cancellationToken = default)
        {
            return await _sqlHelper.ExecuteScalarAsync<int>(
                "[fee].[usp_FEE_Concession_Review]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@ConcessionId", concessionId),
                    SqlParameterHelper.InputString("@Status", status, 24),
                    SqlParameterHelper.InputBigInt("@ReviewedByUserId", reviewedByUserId)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public Task<IReadOnlyList<FeePaymentDto>> ListPaymentsAsync(long? studentId = null, string? clearanceStatus = null, DateTime? fromDate = null, DateTime? toDate = null, CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[fee].[usp_FEE_Payment_List]",
                r => new FeePaymentDto
                {
                    PaymentId = r.GetInt64(r.GetOrdinal("PaymentId")),
                    ReceiptNo = r.GetString(r.GetOrdinal("ReceiptNo")),
                    DemandId = r.GetInt64(r.GetOrdinal("DemandId")),
                    DemandNo = r.GetString(r.GetOrdinal("DemandNo")),
                    FeeHeadCode = r.GetString(r.GetOrdinal("FeeHeadCode")),
                    FeeCategory = r.GetString(r.GetOrdinal("FeeCategory")),
                    StudentId = r.GetInt64(r.GetOrdinal("StudentId")),
                    EnrolmentNo = r.GetString(r.GetOrdinal("EnrolmentNo")),
                    StudentName = r.GetString(r.GetOrdinal("StudentName")),
                    AmountInr = r.GetDecimal(r.GetOrdinal("AmountInr")),
                    PaymentMode = r.GetString(r.GetOrdinal("PaymentMode")),
                    GatewayOrderId = r.IsDBNull(r.GetOrdinal("GatewayOrderId")) ? null : r.GetString(r.GetOrdinal("GatewayOrderId")),
                    GatewayPaymentId = r.IsDBNull(r.GetOrdinal("GatewayPaymentId")) ? null : r.GetString(r.GetOrdinal("GatewayPaymentId")),
                    InstrumentNo = r.IsDBNull(r.GetOrdinal("InstrumentNo")) ? null : r.GetString(r.GetOrdinal("InstrumentNo")),
                    BankName = r.IsDBNull(r.GetOrdinal("BankName")) ? null : r.GetString(r.GetOrdinal("BankName")),
                    ClearanceStatus = r.GetString(r.GetOrdinal("ClearanceStatus")),
                    BouncePenaltyInr = r.GetDecimal(r.GetOrdinal("BouncePenaltyInr")),
                    PaidAtUtc = r.GetDateTime(r.GetOrdinal("PaidAtUtc")),
                    Remarks = r.IsDBNull(r.GetOrdinal("Remarks")) ? null : r.GetString(r.GetOrdinal("Remarks"))
                },
                new[]
                {
                    SqlParameterHelper.InputBigInt("@StudentId", studentId),
                    SqlParameterHelper.InputString("@ClearanceStatus", clearanceStatus, 24),
                    SqlParameterHelper.Input("@FromDate", SqlDbType.Date, fromDate?.Date),
                    SqlParameterHelper.Input("@ToDate", SqlDbType.Date, toDate?.Date)
                },
                cancellationToken);
        }

        public async Task<RecordFeePaymentResultDto> RecordPaymentAsync(RecordFeePaymentRequest request, long? collectedByUserId, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteSingleAsync(
                "[fee].[usp_FEE_Payment_Record]",
                r => new RecordFeePaymentResultDto
                {
                    ResultCode = r.GetInt32(r.GetOrdinal("ResultCode")),
                    ResultMessage = r.GetString(r.GetOrdinal("ResultMessage")),
                    PaymentId = r.IsDBNull(r.GetOrdinal("PaymentId")) ? null : r.GetInt64(r.GetOrdinal("PaymentId")),
                    ReceiptNo = r.IsDBNull(r.GetOrdinal("ReceiptNo")) ? null : r.GetString(r.GetOrdinal("ReceiptNo"))
                },
                new[]
                {
                    SqlParameterHelper.InputBigInt("@DemandId", request.DemandId),
                    SqlParameterHelper.Input("@AmountInr", SqlDbType.Decimal, request.AmountInr),
                    SqlParameterHelper.InputString("@PaymentMode", request.PaymentMode, 24),
                    SqlParameterHelper.InputString("@GatewayOrderId", request.GatewayOrderId, 64),
                    SqlParameterHelper.InputString("@GatewayPaymentId", request.GatewayPaymentId, 64),
                    SqlParameterHelper.InputString("@InstrumentNo", request.InstrumentNo, 64),
                    SqlParameterHelper.InputString("@BankName", request.BankName, 100),
                    SqlParameterHelper.InputBigInt("@CollectedByUserId", collectedByUserId),
                    SqlParameterHelper.InputString("@Remarks", request.Remarks, 300)
                },
                cancellationToken).ConfigureAwait(false) ?? new RecordFeePaymentResultDto { ResultCode = -1, ResultMessage = "No response from payment SP." };
        }

        public async Task<int> UpdateChequeStatusAsync(long paymentId, string clearanceStatus, decimal bouncePenaltyInr, CancellationToken cancellationToken = default)
        {
            return await _sqlHelper.ExecuteScalarAsync<int>(
                "[fee].[usp_FEE_Payment_UpdateChequeStatus]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@PaymentId", paymentId),
                    SqlParameterHelper.InputString("@ClearanceStatus", clearanceStatus, 24),
                    SqlParameterHelper.Input("@BouncePenaltyInr", SqlDbType.Decimal, bouncePenaltyInr)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public async Task<WebhookProcessResultDto> ProcessWebhookPaymentAsync(string webhookEventId, string gatewayName, string payloadHashHex, long demandId, decimal amountInr, string orderId, string gatewayPaymentId, CancellationToken cancellationToken = default)
        {
            return await _sqlHelper.ExecuteSingleAsync(
                "[fee].[usp_FEE_Webhook_ProcessPayment]",
                r => new WebhookProcessResultDto
                {
                    IsDuplicate = r.GetInt32(r.GetOrdinal("IsDuplicate")),
                    PaymentId = r.IsDBNull(r.GetOrdinal("PaymentId")) ? null : r.GetInt64(r.GetOrdinal("PaymentId")),
                    ReceiptNo = r.IsDBNull(r.GetOrdinal("ReceiptNo")) ? null : r.GetString(r.GetOrdinal("ReceiptNo"))
                },
                new[]
                {
                    SqlParameterHelper.InputString("@WebhookEventId", webhookEventId, 100),
                    SqlParameterHelper.InputString("@GatewayName", gatewayName, 32),
                    SqlParameterHelper.InputString("@PayloadHashHex", payloadHashHex, 64),
                    SqlParameterHelper.InputBigInt("@DemandId", demandId),
                    SqlParameterHelper.Input("@AmountInr", SqlDbType.Decimal, amountInr),
                    SqlParameterHelper.InputString("@GatewayOrderId", orderId, 64),
                    SqlParameterHelper.InputString("@GatewayPaymentId", gatewayPaymentId, 64)
                },
                cancellationToken).ConfigureAwait(false) ?? new WebhookProcessResultDto { IsDuplicate = -1 };
        }

        public Task<IReadOnlyList<FeeRefundDto>> ListRefundsAsync(long? studentId = null, string? status = null, CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[fee].[usp_FEE_Refund_List]",
                r => new FeeRefundDto
                {
                    RefundId = r.GetInt64(r.GetOrdinal("RefundId")),
                    PaymentId = r.GetInt64(r.GetOrdinal("PaymentId")),
                    ReceiptNo = r.GetString(r.GetOrdinal("ReceiptNo")),
                    StudentId = r.GetInt64(r.GetOrdinal("StudentId")),
                    EnrolmentNo = r.GetString(r.GetOrdinal("EnrolmentNo")),
                    StudentName = r.GetString(r.GetOrdinal("StudentName")),
                    AmountInr = r.GetDecimal(r.GetOrdinal("AmountInr")),
                    Reason = r.GetString(r.GetOrdinal("Reason")),
                    Status = r.GetString(r.GetOrdinal("Status")),
                    ReviewedByUserId = r.IsDBNull(r.GetOrdinal("ReviewedByUserId")) ? null : r.GetInt64(r.GetOrdinal("ReviewedByUserId")),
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

        public async Task<long> SaveOrReviewRefundAsync(long? refundId, long? paymentId, decimal amountInr, string? reason, string status, long? reviewedByUserId, CancellationToken cancellationToken = default)
        {
            return await _sqlHelper.ExecuteScalarAsync<long>(
                "[fee].[usp_FEE_Refund_SaveOrReview]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@RefundId", refundId),
                    SqlParameterHelper.InputBigInt("@PaymentId", paymentId),
                    SqlParameterHelper.Input("@AmountInr", SqlDbType.Decimal, amountInr),
                    SqlParameterHelper.InputString("@Reason", reason, 300),
                    SqlParameterHelper.InputString("@Status", status, 24),
                    SqlParameterHelper.InputBigInt("@ReviewedByUserId", reviewedByUserId)
                },
                cancellationToken).ConfigureAwait(false);
        }
    }
}
