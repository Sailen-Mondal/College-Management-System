// Author: Anushka
// Date: 2026-12-02
// Purpose: Repository contract for Module 06 Timetable stored procedure operations (FR-TT-01..04).

using CMS.Models.Timetable;

namespace CMS.DataAccess.Timetable
{
    public interface ITimetableRepository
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

        Task<SectionLookupDto?> GetSectionLookupAsync(
            long sectionId,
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

        Task<TimetableEntryDto?> GetEntryByIdAsync(
            long timetableEntryId,
            CancellationToken cancellationToken = default);

        Task<long> UpsertEntryAsync(
            UpsertTimetableEntryRequest request,
            long? createdByUserId,
            CancellationToken cancellationToken = default);

        Task<int> SetEntryStatusAsync(
            long timetableEntryId,
            bool isActive,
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

        Task<TimetableSubstituteDto?> GetSubstituteByIdAsync(
            long substituteAssignmentId,
            CancellationToken cancellationToken = default);

        Task<long> AssignSubstituteAsync(
            AssignSubstituteRequest request,
            long? leaveRequestId,
            long? assignedByUserId,
            CancellationToken cancellationToken = default);

        Task<int> UpdateSubstituteStatusAsync(
            long substituteAssignmentId,
            string status,
            string? remarks = null,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<AvailableSubstituteDto>> ListAvailableSubstitutesAsync(
            long timetableEntryId,
            DateTime substitutionDate,
            CancellationToken cancellationToken = default);
    }
}
