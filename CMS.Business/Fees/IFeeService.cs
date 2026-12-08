// Author: Anushka
// Date: 2026-12-03
// Purpose: Service contracts for Module 09 Fees and Finance (FR-FEE-01..08).

using CMS.Business.Common;
using CMS.Models.Fees;

namespace CMS.Business.Fees
{
    public sealed class FeeOptions
    {
        public const string SectionName = "Fees";
        public string WebhookSecret { get; set; } = string.Empty;
        public bool AllowNonProdFallbackSecret { get; set; } = true;
    }

    public interface IFeeService : IFeeDuesGateway, IFeeDemandIssuer
    {
        Task<IReadOnlyList<FeeStructureDto>> ListStructuresAsync(long? academicYearId = null, long? programId = null, CancellationToken cancellationToken = default);
        Task<long> UpsertStructureAsync(UpsertFeeStructureRequest request, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<StudentFeeDemandDto>> ListDemandsAsync(long? academicYearId = null, long? studentId = null, string? demandStatus = null, bool overdueOnly = false, CancellationToken cancellationToken = default);
        Task<int> GenerateTermDemandsAsync(GenerateTermDemandsRequest request, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<FeeConcessionDto>> ListConcessionsAsync(long? studentId = null, string? status = null, CancellationToken cancellationToken = default);
        Task<long> CreateConcessionAsync(CreateConcessionRequest request, CancellationToken cancellationToken = default);
        Task<int> ReviewConcessionAsync(long concessionId, ReviewConcessionRequest request, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<FeePaymentDto>> ListPaymentsAsync(long? studentId = null, string? clearanceStatus = null, CancellationToken cancellationToken = default);
        Task<RecordFeePaymentResultDto> RecordPaymentAsync(RecordFeePaymentRequest request, CancellationToken cancellationToken = default);
        Task<int> UpdateChequeStatusAsync(long paymentId, UpdateChequeStatusRequest request, CancellationToken cancellationToken = default);
        Task<WebhookProcessResultDto> ProcessVerifiedWebhookAsync(string rawBody, string signatureHeader, PaymentWebhookPayload payload, CancellationToken cancellationToken = default);
        Task<byte[]> RenderReceiptPdfAsync(long paymentId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<FeeRefundDto>> ListRefundsAsync(long? studentId = null, string? status = null, CancellationToken cancellationToken = default);
        Task<long> CreateRefundAsync(CreateRefundRequest request, CancellationToken cancellationToken = default);
        Task<long> ReviewRefundAsync(long refundId, ReviewConcessionRequest request, CancellationToken cancellationToken = default);

        Task<int> SendDueRemindersAsync(long? academicYearId = null, CancellationToken cancellationToken = default);
        Task<byte[]> ExportOutstandingExcelAsync(long? academicYearId = null, CancellationToken cancellationToken = default);
        Task<string> ExportTallyXmlAsync(DateTime? fromDate = null, DateTime? toDate = null, CancellationToken cancellationToken = default);
    }
}
