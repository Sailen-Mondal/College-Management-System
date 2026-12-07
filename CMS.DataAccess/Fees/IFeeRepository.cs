// Author: Anushka
// Date: 2026-12-03
// Purpose: Repository abstraction for Module 09 Fees and Finance stored procedures.

using CMS.Models.Common;
using CMS.Models.Fees;

namespace CMS.DataAccess.Fees
{
    public interface IFeeRepository
    {
        Task<IReadOnlyList<FeeStructureDto>> ListStructuresAsync(long? academicYearId = null, long? programId = null, CancellationToken cancellationToken = default);
        Task<long> UpsertStructureAsync(UpsertFeeStructureRequest request, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<StudentFeeDemandDto>> ListDemandsAsync(long? academicYearId = null, long? studentId = null, string? demandStatus = null, bool overdueOnly = false, CancellationToken cancellationToken = default);
        Task<int> GenerateTermDemandsAsync(GenerateTermDemandsRequest request, CancellationToken cancellationToken = default);
        Task<ServiceFeeDemandResult> CreateDemandFromServiceAsync(ServiceFeeDemandRequest request, CancellationToken cancellationToken = default);
        Task<FeeDuesEligibilityResult> CheckStudentEligibilityAsync(long studentId, long? academicYearId = null, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<FeeConcessionDto>> ListConcessionsAsync(long? studentId = null, string? status = null, CancellationToken cancellationToken = default);
        Task<long> CreateConcessionAsync(CreateConcessionRequest request, CancellationToken cancellationToken = default);
        Task<int> ReviewConcessionAsync(long concessionId, string status, long reviewedByUserId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<FeePaymentDto>> ListPaymentsAsync(long? studentId = null, string? clearanceStatus = null, DateTime? fromDate = null, DateTime? toDate = null, CancellationToken cancellationToken = default);
        Task<RecordFeePaymentResultDto> RecordPaymentAsync(RecordFeePaymentRequest request, long? collectedByUserId, CancellationToken cancellationToken = default);
        Task<int> UpdateChequeStatusAsync(long paymentId, string clearanceStatus, decimal bouncePenaltyInr, CancellationToken cancellationToken = default);
        Task<WebhookProcessResultDto> ProcessWebhookPaymentAsync(string webhookEventId, string gatewayName, string payloadHashHex, long demandId, decimal amountInr, string orderId, string gatewayPaymentId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<FeeRefundDto>> ListRefundsAsync(long? studentId = null, string? status = null, CancellationToken cancellationToken = default);
        Task<long> SaveOrReviewRefundAsync(long? refundId, long? paymentId, decimal amountInr, string? reason, string status, long? reviewedByUserId, CancellationToken cancellationToken = default);
    }
}
