// Author: Anushka
// Date: 2026-12-03
// Purpose: Service contracts for Module 03 Admissions (FR-ADM-01..08).

using CMS.Models.Admissions;

namespace CMS.Business.Admissions
{
    public interface IAdmissionsService
    {
        Task<IReadOnlyList<AdmissionCycleDto>> ListCyclesAsync(long? academicYearId = null, bool? activeOnly = true, CancellationToken cancellationToken = default);
        Task<long> UpsertCycleAsync(UpsertAdmissionCycleRequest request, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<AdmissionApplicationDto>> ListApplicationsAsync(long? cycleId = null, long? programId = null, string? scrutinyStatus = null, string? category = null, string? searchTerm = null, CancellationToken cancellationToken = default);
        Task<AdmissionApplicationDto> TrackApplicationAsync(string applicationNo, string mobile, CancellationToken cancellationToken = default);
        Task<SubmitApplicationResultDto> SubmitApplicationAsync(SubmitApplicationRequest request, CancellationToken cancellationToken = default);
        Task<long> UploadDocumentAsync(long applicationId, string documentType, string originalFileName, string contentType, Stream contentStream, CancellationToken cancellationToken = default);
        Task<int> RecordApplicationPaymentAsync(long applicationId, RecordApplicationPaymentRequest request, CancellationToken cancellationToken = default);
        Task<AdmissionApplicationDto> TransitionStageAsync(long applicationId, TransitionScrutinyStageRequest request, CancellationToken cancellationToken = default);
        Task<MeritGenerationResultDto> GenerateMeritListAsync(long cycleId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<AdmissionAnalyticsItemDto>> GetAnalyticsSummaryAsync(long? academicYearId = null, CancellationToken cancellationToken = default);
    }
}
