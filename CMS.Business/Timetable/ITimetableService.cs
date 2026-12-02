// Author: Anushka
// Date: 2026-12-02
// Purpose: Business service contract for Module 06 Timetable scheduling, 4-way clash checks, substitutes, and PDF export (FR-TT-01..04).

using CMS.Models.Timetable;

namespace CMS.Business.Timetable
{
    public interface ITimetableService
    {
        Task<IReadOnlyList<PeriodSlotDto>> ListPeriodSlotsAsync(
            long? academicYearId = null,
            bool? activeOnly = null,
            bool includeBreaks = true,
            CancellationToken cancellationToken = default);

        Task<long> UpsertPeriodSlotAsync(
            UpsertPeriodSlotRequest request,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<RoomDto>> ListRoomsAsync(
            long? departmentId = null,
            string? roomType = null,
            bool? activeOnly = null,
            string? searchTerm = null,
            CancellationToken cancellationToken = default);

        Task<long> UpsertRoomAsync(
            UpsertRoomRequest request,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<TimetableEntryDto>> ListEntriesAsync(
            long? academicYearId = null,
            int? semesterNumber = null,
            long? sectionId = null,
            long? facultyId = null,
            long? roomId = null,
            long? departmentId = null,
            int? dayOfWeek = null,
            string? electiveGroupCode = null,
            bool? activeOnly = true,
            CancellationToken cancellationToken = default);

        Task<TimetableEntryDto> GetEntryByIdAsync(
            long timetableEntryId,
            CancellationToken cancellationToken = default);

        Task<TimetableClashCheckResultDto> CheckClashesAsync(
            UpsertTimetableEntryRequest request,
            CancellationToken cancellationToken = default);

        Task<long> UpsertEntryAsync(
            UpsertTimetableEntryRequest request,
            CancellationToken cancellationToken = default);

        Task<int> SetEntryStatusAsync(
            long timetableEntryId,
            bool isActive,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<TimetableEntryDto>> GetSectionTimetableAsync(
            long sectionId,
            long? academicYearId = null,
            int? semesterNumber = null,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<TimetableEntryDto>> GetFacultyTimetableAsync(
            long facultyId,
            long? academicYearId = null,
            int? semesterNumber = null,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<TimetableEntryDto>> GetRoomTimetableAsync(
            long roomId,
            long? academicYearId = null,
            int? semesterNumber = null,
            CancellationToken cancellationToken = default);

        Task<byte[]> ExportTimetablePdfAsync(
            string viewType,
            long targetId,
            long? academicYearId = null,
            int? semesterNumber = null,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<TimetableSubstituteDto>> ListSubstitutesAsync(
            long? academicYearId = null,
            long? departmentId = null,
            long? originalFacultyId = null,
            long? substituteFacultyId = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            string? status = null,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<AvailableSubstituteDto>> ListAvailableSubstitutesAsync(
            long timetableEntryId,
            DateTime substitutionDate,
            CancellationToken cancellationToken = default);

        Task<long> AssignSubstituteAsync(
            AssignSubstituteRequest request,
            CancellationToken cancellationToken = default);

        Task<int> UpdateSubstituteStatusAsync(
            long substituteAssignmentId,
            UpdateSubstituteStatusRequest request,
            CancellationToken cancellationToken = default);
    }
}
