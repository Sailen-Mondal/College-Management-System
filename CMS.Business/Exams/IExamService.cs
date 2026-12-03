// Author: Anushka
// Date: 2026-12-03
// Purpose: Service contracts for Module 08 Examinations and Results (FR-EXM-01..08).

using CMS.Models.Exams;

namespace CMS.Business.Exams
{
    public interface IExamService
    {
        Task<IReadOnlyList<ExamTypeDto>> ListTypesAsync(CancellationToken cancellationToken = default);
        Task<long> UpsertTypeAsync(UpsertExamTypeRequest request, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ExamCycleDto>> ListCyclesAsync(long? academicYearId = null, CancellationToken cancellationToken = default);
        Task<long> UpsertCycleAsync(UpsertExamCycleRequest request, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ExamDateSheetItemDto>> ListDateSheetAsync(long? examCycleId = null, CancellationToken cancellationToken = default);
        Task<UpsertDateSheetResultDto> UpsertDateSheetAsync(UpsertExamDateSheetRequest request, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<HallTicketDto>> ListHallTicketsAsync(long? examCycleId = null, long? studentId = null, CancellationToken cancellationToken = default);
        Task<HallTicketDto> EvaluateAndIssueHallTicketAsync(EvaluateHallTicketRequest request, CancellationToken cancellationToken = default);
        Task<byte[]> RenderHallTicketPdfAsync(long examCycleId, long studentId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<ExamMarkDto>> ListMarksAsync(long? examCycleId = null, long? examTypeId = null, long? courseId = null, CancellationToken cancellationToken = default);
        Task<long> SaveMarkAsync(SaveExamMarkRequest request, CancellationToken cancellationToken = default);
        Task<int> ImportMarksExcelAsync(long examCycleId, long examTypeId, long courseId, Stream excelStream, CancellationToken cancellationToken = default);
        Task<int> LockMarksAsync(LockExamMarksRequest request, CancellationToken cancellationToken = default);
        Task<int> ModerateMarkAsync(long markId, ModerateMarkRequest request, CancellationToken cancellationToken = default);

        Task<int> ProcessCycleResultsAsync(long examCycleId, CancellationToken cancellationToken = default);
        Task<int> PublishCycleResultsAsync(long examCycleId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<StudentSemesterResultDto>> ListResultsAsync(long? examCycleId = null, long? studentId = null, CancellationToken cancellationToken = default);
        Task<byte[]> RenderGradeCardPdfAsync(long examCycleId, long studentId, CancellationToken cancellationToken = default);
        Task<ExamAnalyticsDto> GetResultAnalyticsAsync(long examCycleId, CancellationToken cancellationToken = default);
    }
}
