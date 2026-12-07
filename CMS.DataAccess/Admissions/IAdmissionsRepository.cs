// Author: Anushka
// Date: 2026-12-03
// Purpose: Repository abstraction for Module 03 Admissions stored procedures.

using CMS.Models.Admissions;

namespace CMS.DataAccess.Admissions
{
    public interface IAdmissionsRepository
    {
        Task<IReadOnlyList<AdmissionCycleDto>> ListCyclesAsync(long? academicYearId = null, bool? activeOnly = true, CancellationToken cancellationToken = default);
        Task<long> UpsertCycleAsync(UpsertAdmissionCycleRequest request, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<AdmissionApplicationDto>> ListApplicationsAsync(long? cycleId = null, long? programId = null, string? scrutinyStatus = null, string? category = null, string? searchTerm = null, CancellationToken cancellationToken = default);
        Task<AdmissionApplicationDto?> GetApplicationAsync(long? applicationId = null, string? applicationNo = null, string? mobile = null, CancellationToken cancellationToken = default);
        Task<SubmitApplicationResultDto> SubmitApplicationAsync(SubmitApplicationRequest request, CancellationToken cancellationToken = default);
        Task<int> RecordPaymentAsync(long applicationId, string paymentReference, CancellationToken cancellationToken = default);
        Task<long> AttachDocumentAsync(long applicationId, string documentType, string originalFileName, string storageKey, string contentType, long sizeBytes, string sha256Hex, string scanStatus, CancellationToken cancellationToken = default);
        Task<int> UpdateStageAsync(long applicationId, string toStatus, string? remarks, long? actorUserId, long? enrolledStudentId = null, string? enrolmentNo = null, CancellationToken cancellationToken = default);
        Task<int> SaveMeritSlotAsync(long applicationId, int meritRank, string allocatedCategory, bool shortlist, long? actorUserId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<AdmissionAnalyticsItemDto>> GetAnalyticsSummaryAsync(long? academicYearId = null, CancellationToken cancellationToken = default);
    }
}
