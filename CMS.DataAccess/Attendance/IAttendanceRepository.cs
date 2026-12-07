// Author: Anushka
// Date: 2026-12-03
// Purpose: Repository abstraction for Module 07 Attendance stored procedure execution.

using CMS.Models.Attendance;

namespace CMS.DataAccess.Attendance
{
    public interface IAttendanceRepository
    {
        Task<IReadOnlyList<StudentRosterItemDto>> ListRosterBySectionAsync(
            long academicYearId,
            long sectionId,
            string? labBatchCode = null,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<AttendanceSessionSummaryDto>> ListSessionsAsync(
            long? academicYearId = null,
            long? sectionId = null,
            long? courseId = null,
            long? facultyId = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            CancellationToken cancellationToken = default);

        Task<AttendanceSessionSummaryDto?> GetSessionByIdAsync(long sessionId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<AttendanceRecordDto>> ListSessionRecordsAsync(long sessionId, CancellationToken cancellationToken = default);

        Task<long> SaveSessionMarkingsAsync(
            long timetableEntryId,
            DateTime attendanceDate,
            DateTime editWindowExpiresAtUtc,
            long? actorUserId,
            bool isOverride,
            string? overrideReason,
            IReadOnlyList<StudentAttendanceMarkInput> markings,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<StudentSubjectAttendanceDto>> ListStudentPercentagesAsync(
            long? academicYearId = null,
            long? sectionId = null,
            long? courseId = null,
            long? studentId = null,
            decimal? belowPercent = null,
            CancellationToken cancellationToken = default);

        Task<bool> TryRecordAlertWithCooldownAsync(
            long academicYearId,
            long studentId,
            long courseId,
            decimal currentPercent,
            decimal thresholdPercent,
            string channel,
            string recipient,
            int cooldownHours,
            long? outboxJobId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<DailyAbsenteeItemDto>> ListDailyAbsenteesAsync(
            DateTime attendanceDate,
            long? academicYearId = null,
            long? sectionId = null,
            long? courseId = null,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<MonthlyRegisterEntryDto>> ListMonthlyRegisterAsync(
            long academicYearId,
            int yearNumber,
            int monthNumber,
            long? sectionId = null,
            long? courseId = null,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<ExamAttendanceEligibilityDto>> GetExamEligibilitySummaryAsync(
            long academicYearId,
            int? semesterNumber = null,
            long? sectionId = null,
            long? studentId = null,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<CondonationRequestDto>> ListCondonationsAsync(
            long? academicYearId = null,
            string? status = null,
            long? studentId = null,
            CancellationToken cancellationToken = default);

        Task<long> CreateCondonationAsync(CreateCondonationRequest request, CancellationToken cancellationToken = default);

        Task<int> ReviewCondonationAsync(
            long condonationRequestId,
            string status,
            long reviewedByUserId,
            string? reviewerRemarks,
            CancellationToken cancellationToken = default);

        Task<bool> InsertBiometricPunchWithDebounceAsync(
            BiometricPunchInput punch,
            string sourceFormat,
            int debounceSeconds,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<BiometricPunchLogDto>> ListBiometricPunchesAsync(
            string? employeeCode = null,
            int maxRows = 100,
            CancellationToken cancellationToken = default);
    }
}
