// Author: Anushka
// Date: 2026-12-03
// Purpose: Attendance business contracts and Sprint 3 Exam Eligibility Reader interface (v0.4-sprint3-contracts).

using CMS.Models.Attendance;

namespace CMS.Business.Attendance
{
    public interface IAttendanceEligibilityReader
    {
        Task<IReadOnlyList<ExamAttendanceEligibilityDto>> GetExamEligibilitySummaryAsync(
            long academicYearId,
            int? semesterNumber = null,
            long? sectionId = null,
            long? studentId = null,
            CancellationToken cancellationToken = default);
    }

    public interface IAttendanceService : IAttendanceEligibilityReader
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

        Task<AttendanceSessionDetailDto> GetSessionDetailAsync(long sessionId, CancellationToken cancellationToken = default);

        Task<CapturePeriodAttendanceResultDto> CapturePeriodAttendanceAsync(
            CapturePeriodAttendanceRequest request,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<StudentSubjectAttendanceDto>> ListStudentPercentagesAsync(
            long? academicYearId = null,
            long? sectionId = null,
            long? courseId = null,
            long? studentId = null,
            decimal? belowPercent = null,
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

        Task<byte[]> ExportMonthlyRegisterExcelAsync(
            long academicYearId,
            int yearNumber,
            int monthNumber,
            long? sectionId = null,
            long? courseId = null,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<CondonationRequestDto>> ListCondonationsAsync(
            long? academicYearId = null,
            string? status = null,
            long? studentId = null,
            CancellationToken cancellationToken = default);

        Task<long> CreateCondonationAsync(CreateCondonationRequest request, CancellationToken cancellationToken = default);

        Task<int> ReviewCondonationAsync(
            long condonationRequestId,
            ReviewCondonationRequest request,
            CancellationToken cancellationToken = default);

        Task<BiometricImportResultDto> ImportBiometricPunchesAsync(
            BiometricBatchImportRequest request,
            CancellationToken cancellationToken = default);

        Task<BiometricImportResultDto> ImportBiometricCsvAsync(
            Stream csvStream,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<BiometricPunchLogDto>> ListBiometricPunchesAsync(
            string? employeeCode = null,
            int maxRows = 100,
            CancellationToken cancellationToken = default);
    }
}
