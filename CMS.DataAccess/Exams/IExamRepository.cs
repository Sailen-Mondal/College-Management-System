// Author: Anushka
// Date: 2026-12-03
// Purpose: Repository abstraction for Module 08 Examinations and Results stored procedures.

using CMS.Models.Exams;

namespace CMS.DataAccess.Exams
{
    public interface IExamRepository
    {
        Task<IReadOnlyList<ExamTypeDto>> ListTypesAsync(CancellationToken cancellationToken = default);
        Task<long> UpsertTypeAsync(UpsertExamTypeRequest request, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ExamCycleDto>> ListCyclesAsync(long? academicYearId = null, CancellationToken cancellationToken = default);
        Task<long> UpsertCycleAsync(UpsertExamCycleRequest request, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ExamDateSheetItemDto>> ListDateSheetAsync(long? examCycleId = null, CancellationToken cancellationToken = default);
        Task<UpsertDateSheetResultDto> UpsertDateSheetAsync(UpsertExamDateSheetRequest request, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<HallTicketDto>> ListHallTicketsAsync(long? examCycleId = null, long? studentId = null, CancellationToken cancellationToken = default);
        Task<(long HallTicketId, string HallTicketNo)> SaveHallTicketAsync(long examCycleId, long studentId, string enrolmentNo, string studentName, decimal attendancePercent, string attendanceStatus, bool isFeeCleared, bool isOverride, string? overrideReason, string eligibilityStatus, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ExamMarkDto>> ListMarksAsync(long? examCycleId = null, long? examTypeId = null, long? courseId = null, long? studentId = null, CancellationToken cancellationToken = default);
        Task<(int ResultCode, string ResultMessage, long? MarkId)> UpsertMarkAsync(SaveExamMarkRequest request, long? facultyId, CancellationToken cancellationToken = default);
        Task<int> LockMarksAsync(LockExamMarksRequest request, CancellationToken cancellationToken = default);
        Task<int> ModerateMarkAsync(long markId, decimal revisedMarks, string moderationType, string reason, long approvedByUserId, CancellationToken cancellationToken = default);
        Task SaveCourseAndSemesterResultAsync(StudentSemesterResultDto semResult, StudentCourseResultDto courseResult, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<StudentSemesterResultDto>> ListSemesterResultsAsync(long? examCycleId = null, long? studentId = null, bool publishedOnly = false, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<StudentCourseResultDto>> ListCourseResultsAsync(long examCycleId, long? studentId = null, CancellationToken cancellationToken = default);
        Task<int> PublishCycleResultsAsync(long examCycleId, CancellationToken cancellationToken = default);
    }
}
