// Author: Anushka
// Date: 2026-12-02
// Purpose: Implements Timetable scheduling, 4-way clash detection (faculty, room, section+batch A/B/C, open-elective cohort), substitute verification against fac.FacultyLeaveRequests, and PDF export (FR-TT-01..04).

using System.Globalization;
using System.Text.Json;
using CMS.Business.Common;
using CMS.DataAccess.Faculty;
using CMS.DataAccess.Timetable;
using CMS.Models.Common;
using CMS.Models.Timetable;

namespace CMS.Business.Timetable
{
    public sealed class TimetableService : ITimetableService
    {
        private readonly ITimetableRepository _repository;
        private readonly IFacultyRepository _facultyRepository;
        private readonly IPdfDocumentRenderer _pdfRenderer;
        private readonly ICurrentUserContext? _currentUser;
        private readonly IAuditService? _auditService;
        private readonly INotificationDispatcher? _notificationDispatcher;

        public TimetableService(
            ITimetableRepository repository,
            IFacultyRepository facultyRepository,
            IPdfDocumentRenderer pdfRenderer,
            ICurrentUserContext? currentUser = null,
            IAuditService? auditService = null,
            INotificationDispatcher? notificationDispatcher = null)
        {
            ArgumentNullException.ThrowIfNull(repository);
            ArgumentNullException.ThrowIfNull(facultyRepository);
            ArgumentNullException.ThrowIfNull(pdfRenderer);

            _repository = repository;
            _facultyRepository = facultyRepository;
            _pdfRenderer = pdfRenderer;
            _currentUser = currentUser;
            _auditService = auditService;
            _notificationDispatcher = notificationDispatcher;
        }

        public Task<IReadOnlyList<PeriodSlotDto>> ListPeriodSlotsAsync(
            long? academicYearId = null,
            bool? activeOnly = null,
            bool includeBreaks = true,
            CancellationToken cancellationToken = default)
        {
            return _repository.ListPeriodSlotsAsync(academicYearId, activeOnly, includeBreaks, cancellationToken);
        }

        public async Task<long> UpsertPeriodSlotAsync(
            UpsertPeriodSlotRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureRequired(request.SlotCode, nameof(request.SlotCode));
            EnsureRequired(request.SlotName, nameof(request.SlotName));

            if (request.PeriodNumber < 1 || request.PeriodNumber > 20)
            {
                throw new ArgumentException("PeriodNumber must be between 1 and 20.", nameof(request));
            }

            if (request.EndTime <= request.StartTime)
            {
                throw new ArgumentException("EndTime must be later than StartTime.", nameof(request));
            }

            request.SlotCode = request.SlotCode.Trim().ToUpperInvariant();
            request.SlotName = request.SlotName.Trim();
            request.ShiftName = string.IsNullOrWhiteSpace(request.ShiftName) ? "Day" : request.ShiftName.Trim();
            request.WorkingDaysCsv = NormalizeWorkingDaysCsv(request.WorkingDaysCsv);

            if (request.IsActive)
            {
                var existingSlots = await _repository
                    .ListPeriodSlotsAsync(request.AcademicYearId, activeOnly: null, includeBreaks: true, cancellationToken)
                    .ConfigureAwait(false);

                var targetSlotId = request.PeriodSlotId;
                if (!targetSlotId.HasValue)
                {
                    targetSlotId = existingSlots
                        .FirstOrDefault(s =>
                            s.AcademicYearId == request.AcademicYearId
                            && string.Equals(s.SlotCode, request.SlotCode, StringComparison.OrdinalIgnoreCase))
                        ?.PeriodSlotId;
                }

                var overlap = existingSlots.FirstOrDefault(s =>
                    s.IsActive
                    && (!targetSlotId.HasValue || s.PeriodSlotId != targetSlotId.Value)
                    && s.AcademicYearId == request.AcademicYearId
                    && string.Equals(s.ShiftName, request.ShiftName, StringComparison.OrdinalIgnoreCase)
                    && s.StartTime < request.EndTime
                    && s.EndTime > request.StartTime);

                if (overlap != null)
                {
                    throw new InvalidOperationException(
                        $"Period slot time {request.StartTime:hh\\:mm}-{request.EndTime:hh\\:mm} overlaps active slot {overlap.SlotCode} ({overlap.StartTime:hh\\:mm}-{overlap.EndTime:hh\\:mm}).");
                }
            }

            var id = await _repository.UpsertPeriodSlotAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync("UPSERT", "tt.PeriodSlots", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public Task<IReadOnlyList<RoomDto>> ListRoomsAsync(
            long? departmentId = null,
            string? roomType = null,
            bool? activeOnly = null,
            string? searchTerm = null,
            CancellationToken cancellationToken = default)
        {
            return _repository.ListRoomsAsync(departmentId, roomType, activeOnly, searchTerm, cancellationToken);
        }

        public async Task<long> UpsertRoomAsync(
            UpsertRoomRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureRequired(request.RoomCode, nameof(request.RoomCode));
            EnsureRequired(request.RoomName, nameof(request.RoomName));

            if (!IsAllowedValue(request.RoomType, TimetableEntityConstants.RoomTypes))
            {
                throw new ArgumentException($"Invalid RoomType '{request.RoomType}'.", nameof(request));
            }

            if (request.Capacity < 1 || request.Capacity > 1000)
            {
                throw new ArgumentException("Capacity must be between 1 and 1000.", nameof(request));
            }

            if (IsAuthenticatedCaller() && !IsAdminOrRegistrar() && _currentUser!.IsInRole(SecurityConstants.HOD))
            {
                if (!request.DepartmentId.HasValue)
                {
                    throw new UnauthorizedAccessException("HOD can manage department-owned rooms only, not shared central rooms.");
                }

                EnsureHodDepartmentAccess(request.DepartmentId.Value, "HOD can manage rooms only within their own department.");

                if (request.RoomId.HasValue)
                {
                    var existingRooms = await _repository.ListRoomsAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
                    var existing = existingRooms.FirstOrDefault(r => r.RoomId == request.RoomId.Value);
                    if (existing != null)
                    {
                        if (!existing.DepartmentId.HasValue)
                        {
                            throw new UnauthorizedAccessException("HOD cannot modify shared central campus rooms.");
                        }

                        EnsureHodDepartmentAccess(existing.DepartmentId.Value, "HOD cannot modify rooms owned by another department.");
                    }
                }
            }

            request.RoomCode = request.RoomCode.Trim().ToUpperInvariant();
            request.RoomName = request.RoomName.Trim();
            request.BuildingName = string.IsNullOrWhiteSpace(request.BuildingName) ? "Main Academic Block" : request.BuildingName.Trim();
            request.FloorLabel = string.IsNullOrWhiteSpace(request.FloorLabel) ? null : request.FloorLabel.Trim();
            request.RoomType = NormalizeCanonical(request.RoomType, TimetableEntityConstants.RoomTypes);

            var id = await _repository.UpsertRoomAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync("UPSERT", "tt.Rooms", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public async Task<IReadOnlyList<TimetableEntryDto>> ListEntriesAsync(
            long? academicYearId = null,
            int? semesterNumber = null,
            long? sectionId = null,
            long? facultyId = null,
            long? roomId = null,
            long? departmentId = null,
            int? dayOfWeek = null,
            string? electiveGroupCode = null,
            bool? activeOnly = true,
            CancellationToken cancellationToken = default)
        {
            var effectiveFacultyId = facultyId;
            if (IsAuthenticatedCaller() && facultyId.HasValue)
            {
                if (IsAdminOrRegistrarOrPrincipal()
                    || _currentUser!.IsInRole(SecurityConstants.HOD)
                    || _currentUser.IsInRole(SecurityConstants.EXAM_CONTROLLER))
                {
                    if (_currentUser!.IsInRole(SecurityConstants.HOD)
                        && !IsAdminOrRegistrarOrPrincipal()
                        && _currentUser.DepartmentId.HasValue)
                    {
                        var facProfile = await _facultyRepository
                            .GetProfileByIdAsync(facultyId: facultyId.Value, cancellationToken: cancellationToken)
                            .ConfigureAwait(false);
                        if (facProfile != null)
                        {
                            EnsureHodDepartmentAccess(facProfile.DepartmentId, "HOD can inspect faculty timetables only within their own department.");
                        }
                    }
                }
                else if (_currentUser.IsInRole(SecurityConstants.FACULTY))
                {
                    effectiveFacultyId = await EnforceFacultySelfScopeAsync(facultyId, cancellationToken).ConfigureAwait(false);
                }
                else
                {
                    throw new UnauthorizedAccessException("You are not authorized to filter timetable entries by faculty.");
                }
            }

            return await _repository
                .ListEntriesAsync(
                    academicYearId,
                    semesterNumber,
                    sectionId,
                    effectiveFacultyId,
                    roomId,
                    departmentId,
                    dayOfWeek,
                    electiveGroupCode,
                    activeOnly,
                    cancellationToken)
                .ConfigureAwait(false);
        }

        public async Task<TimetableEntryDto> GetEntryByIdAsync(
            long timetableEntryId,
            CancellationToken cancellationToken = default)
        {
            if (timetableEntryId <= 0)
            {
                throw new ArgumentException("Valid TimetableEntryId is required.", nameof(timetableEntryId));
            }

            var entry = await _repository.GetEntryByIdAsync(timetableEntryId, cancellationToken).ConfigureAwait(false);
            if (entry == null)
            {
                throw new KeyNotFoundException($"Timetable entry {timetableEntryId} was not found.");
            }

            return entry;
        }

        public async Task<TimetableClashCheckResultDto> CheckClashesAsync(
            UpsertTimetableEntryRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            ValidateEntryFields(request);

            var slots = await _repository
                .ListPeriodSlotsAsync(request.AcademicYearId, activeOnly: null, includeBreaks: true, cancellationToken)
                .ConfigureAwait(false);

            var targetSlot = slots.FirstOrDefault(s => s.PeriodSlotId == request.PeriodSlotId);
            if (targetSlot != null)
            {
                if (!targetSlot.IsActive)
                {
                    throw new InvalidOperationException($"Period slot {targetSlot.SlotCode} is inactive.");
                }

                if (targetSlot.IsBreak)
                {
                    throw new ArgumentException($"Classes cannot be scheduled inside break slot {targetSlot.SlotCode}.", nameof(request));
                }

                if (!IsWorkingDay(targetSlot.WorkingDaysCsv, request.DayOfWeek))
                {
                    throw new ArgumentException(
                        $"{TimetableEntityConstants.GetDayName(request.DayOfWeek)} is not configured as an active working day for slot {targetSlot.SlotCode}.",
                        nameof(request));
                }
            }

            var sameDayEntries = await _repository
                .ListEntriesAsync(
                    academicYearId: request.AcademicYearId,
                    semesterNumber: null,
                    dayOfWeek: request.DayOfWeek,
                    activeOnly: true,
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            var clashes = EvaluateFourWayClashes(request, targetSlot, sameDayEntries);
            return new TimetableClashCheckResultDto
            {
                HasClashes = clashes.Count > 0,
                Clashes = clashes
            };
        }

        public async Task<long> UpsertEntryAsync(
            UpsertTimetableEntryRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            ValidateEntryFields(request);

            request.SessionType = NormalizeCanonical(request.SessionType, TimetableEntityConstants.SessionTypes);
            request.LabBatchCode = NormalizeLabBatch(request.LabBatchCode);
            request.ElectiveGroupCode = string.IsNullOrWhiteSpace(request.ElectiveGroupCode)
                ? null
                : request.ElectiveGroupCode.Trim().ToUpperInvariant();
            request.Remarks = string.IsNullOrWhiteSpace(request.Remarks) ? null : request.Remarks.Trim();

            var section = await _repository.GetSectionLookupAsync(request.SectionId, cancellationToken).ConfigureAwait(false);
            if (section != null)
            {
                if (!section.IsActive)
                {
                    throw new InvalidOperationException($"Section {section.ProgramCode}-{section.SectionCode} is inactive.");
                }

                if (section.AcademicYearId != request.AcademicYearId)
                {
                    throw new ArgumentException("Section does not belong to the specified AcademicYearId.", nameof(request));
                }

                EnsureHodDepartmentAccess(section.DepartmentId, "HOD can schedule timetable entries only for sections in their own department.");
            }

            if (request.TimetableEntryId.HasValue && request.TimetableEntryId.Value > 0)
            {
                var existingEntry = await _repository.GetEntryByIdAsync(request.TimetableEntryId.Value, cancellationToken).ConfigureAwait(false);
                if (existingEntry == null)
                {
                    throw new KeyNotFoundException($"Timetable entry {request.TimetableEntryId.Value} was not found.");
                }

                EnsureHodDepartmentAccess(existingEntry.DepartmentId, "HOD can modify timetable entries only within their own department.");
            }

            var facultyProfile = await _facultyRepository
                .GetProfileByIdAsync(facultyId: request.FacultyId, cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            if (facultyProfile == null)
            {
                throw new KeyNotFoundException($"Faculty profile {request.FacultyId} was not found.");
            }

            if (!string.Equals(facultyProfile.EmploymentStatus, "Active", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"Faculty {facultyProfile.FullName} is '{facultyProfile.EmploymentStatus}' and cannot be scheduled.");
            }

            var rooms = await _repository.ListRoomsAsync(activeOnly: null, cancellationToken: cancellationToken).ConfigureAwait(false);
            var targetRoom = rooms.FirstOrDefault(r => r.RoomId == request.RoomId);
            if (targetRoom != null && !targetRoom.IsActive)
            {
                throw new InvalidOperationException($"Room {targetRoom.RoomCode} is inactive.");
            }

            if (request.IsActive)
            {
                var clashResult = await CheckClashesAsync(request, cancellationToken).ConfigureAwait(false);
                if (clashResult.HasClashes)
                {
                    var summary = string.Join(" | ", clashResult.Clashes.Select(c => c.Description));
                    throw new TimetableClashException(summary, clashResult.Clashes);
                }
            }

            var id = await _repository.UpsertEntryAsync(request, _currentUser?.UserId, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync("UPSERT", "tt.TimetableEntries", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public async Task<int> SetEntryStatusAsync(
            long timetableEntryId,
            bool isActive,
            CancellationToken cancellationToken = default)
        {
            if (timetableEntryId <= 0)
            {
                throw new ArgumentException("Valid TimetableEntryId is required.", nameof(timetableEntryId));
            }

            var existing = await _repository.GetEntryByIdAsync(timetableEntryId, cancellationToken).ConfigureAwait(false);
            if (existing == null)
            {
                throw new KeyNotFoundException($"Timetable entry {timetableEntryId} was not found.");
            }

            EnsureHodDepartmentAccess(existing.DepartmentId, "HOD can modify timetable entries only within their own department.");

            if (isActive && !existing.IsActive)
            {
                var checkReq = new UpsertTimetableEntryRequest
                {
                    TimetableEntryId = existing.TimetableEntryId,
                    AcademicYearId = existing.AcademicYearId,
                    SemesterId = existing.SemesterId,
                    SemesterNumber = existing.SemesterNumber,
                    SectionId = existing.SectionId,
                    CourseId = existing.CourseId,
                    FacultyId = existing.FacultyId,
                    RoomId = existing.RoomId,
                    PeriodSlotId = existing.PeriodSlotId,
                    DayOfWeek = existing.DayOfWeek,
                    SessionType = existing.SessionType,
                    LabBatchCode = existing.LabBatchCode,
                    ElectiveGroupCode = existing.ElectiveGroupCode,
                    EffectiveFrom = existing.EffectiveFrom,
                    EffectiveTo = existing.EffectiveTo,
                    IsActive = true
                };

                var clashResult = await CheckClashesAsync(checkReq, cancellationToken).ConfigureAwait(false);
                if (clashResult.HasClashes)
                {
                    throw new TimetableClashException(
                        string.Join(" | ", clashResult.Clashes.Select(c => c.Description)),
                        clashResult.Clashes);
                }
            }

            var updated = await _repository.SetEntryStatusAsync(timetableEntryId, isActive, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync("STATUS_CHANGE", "tt.TimetableEntries", timetableEntryId, new { IsActive = isActive }, cancellationToken).ConfigureAwait(false);
            return updated;
        }

        public Task<IReadOnlyList<TimetableEntryDto>> GetSectionTimetableAsync(
            long sectionId,
            long? academicYearId = null,
            int? semesterNumber = null,
            CancellationToken cancellationToken = default)
        {
            if (sectionId <= 0)
            {
                throw new ArgumentException("Valid SectionId is required.", nameof(sectionId));
            }

            return _repository.ListEntriesAsync(
                academicYearId: academicYearId,
                semesterNumber: semesterNumber,
                sectionId: sectionId,
                activeOnly: true,
                cancellationToken: cancellationToken);
        }

        public async Task<IReadOnlyList<TimetableEntryDto>> GetFacultyTimetableAsync(
            long facultyId,
            long? academicYearId = null,
            int? semesterNumber = null,
            CancellationToken cancellationToken = default)
        {
            if (facultyId <= 0)
            {
                throw new ArgumentException("Valid FacultyId is required.", nameof(facultyId));
            }

            var effectiveFacultyId = facultyId;
            if (IsAuthenticatedCaller() && !IsAdminOrRegistrarOrPrincipal())
            {
                if (_currentUser!.IsInRole(SecurityConstants.HOD))
                {
                    var profile = await _facultyRepository.GetProfileByIdAsync(facultyId: facultyId, cancellationToken: cancellationToken).ConfigureAwait(false);
                    if (profile != null)
                    {
                        EnsureHodDepartmentAccess(profile.DepartmentId, "HOD can inspect faculty timetables only within their own department.");
                    }
                }
                else if (_currentUser.IsInRole(SecurityConstants.FACULTY))
                {
                    effectiveFacultyId = await EnforceFacultySelfScopeAsync(facultyId, cancellationToken).ConfigureAwait(false);
                }
                else if (!_currentUser.IsInRole(SecurityConstants.EXAM_CONTROLLER))
                {
                    throw new UnauthorizedAccessException("You are not authorized to inspect another faculty member's timetable.");
                }
            }

            return await _repository.ListEntriesAsync(
                academicYearId: academicYearId,
                semesterNumber: semesterNumber,
                facultyId: effectiveFacultyId,
                activeOnly: true,
                cancellationToken: cancellationToken).ConfigureAwait(false);
        }

        public Task<IReadOnlyList<TimetableEntryDto>> GetRoomTimetableAsync(
            long roomId,
            long? academicYearId = null,
            int? semesterNumber = null,
            CancellationToken cancellationToken = default)
        {
            if (roomId <= 0)
            {
                throw new ArgumentException("Valid RoomId is required.", nameof(roomId));
            }

            return _repository.ListEntriesAsync(
                academicYearId: academicYearId,
                semesterNumber: semesterNumber,
                roomId: roomId,
                activeOnly: true,
                cancellationToken: cancellationToken);
        }

        public async Task<byte[]> ExportTimetablePdfAsync(
            string viewType,
            long targetId,
            long? academicYearId = null,
            int? semesterNumber = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(viewType))
            {
                throw new ArgumentException("viewType is required (section, faculty, or room).", nameof(viewType));
            }

            if (targetId <= 0)
            {
                throw new ArgumentException("Valid targetId is required.", nameof(targetId));
            }

            var normalizedView = viewType.Trim().ToLowerInvariant();
            IReadOnlyList<TimetableEntryDto> entries;
            string title;

            switch (normalizedView)
            {
                case "section":
                    entries = await GetSectionTimetableAsync(targetId, academicYearId, semesterNumber, cancellationToken).ConfigureAwait(false);
                    var sectionLookup = await _repository.GetSectionLookupAsync(targetId, cancellationToken).ConfigureAwait(false);
                    var sectionLabel = sectionLookup != null
                        ? $"{sectionLookup.ProgramCode} Sem {sectionLookup.SemesterNumber} Sec {sectionLookup.SectionCode}"
                        : entries.FirstOrDefault() is { } secFirst
                            ? $"{secFirst.ProgramCode} Sem {secFirst.SemesterNumber} Sec {secFirst.SectionCode}"
                            : $"Section #{targetId}";
                    title = $"Class Timetable - {sectionLabel}";
                    break;

                case "faculty":
                    entries = await GetFacultyTimetableAsync(targetId, academicYearId, semesterNumber, cancellationToken).ConfigureAwait(false);
                    var faculty = await _facultyRepository.GetProfileByIdAsync(facultyId: targetId, cancellationToken: cancellationToken).ConfigureAwait(false);
                    var facultyLabel = faculty?.FullName ?? entries.FirstOrDefault()?.FacultyName ?? $"Faculty #{targetId}";
                    title = $"Faculty Timetable - {facultyLabel}";
                    break;

                case "room":
                    entries = await GetRoomTimetableAsync(targetId, academicYearId, semesterNumber, cancellationToken).ConfigureAwait(false);
                    var rooms = await _repository.ListRoomsAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
                    var room = rooms.FirstOrDefault(r => r.RoomId == targetId);
                    var roomLabel = room != null
                        ? $"{room.RoomCode} ({room.RoomName})"
                        : entries.FirstOrDefault() is { } rmFirst
                            ? $"{rmFirst.RoomCode} ({rmFirst.RoomName})"
                            : $"Room #{targetId}";
                    title = $"Room Utilization Timetable - {roomLabel}";
                    break;

                default:
                    throw new ArgumentException("viewType must be 'section', 'faculty', or 'room'.", nameof(viewType));
            }

            var effectiveYearId = academicYearId ?? entries.FirstOrDefault()?.AcademicYearId;
            var slots = await _repository
                .ListPeriodSlotsAsync(effectiveYearId, activeOnly: true, includeBreaks: true, cancellationToken)
                .ConfigureAwait(false);

            var orderedDays = new List<int> { 1, 2, 3, 4, 5, 6 };
            if (entries.Any(e => e.DayOfWeek == 7))
            {
                orderedDays.Add(7);
            }

            var columns = new List<string> { "Slot / Time" };
            foreach (var day in orderedDays)
            {
                columns.Add(TimetableEntityConstants.GetDayName(day));
            }

            var rows = new List<IReadOnlyList<string>>();
            foreach (var slot in slots.OrderBy(s => s.PeriodNumber).ThenBy(s => s.StartTime))
            {
                var row = new List<string>
                {
                    $"{slot.SlotCode} ({slot.StartTime:hh\\:mm}-{slot.EndTime:hh\\:mm})"
                };

                foreach (var day in orderedDays)
                {
                    if (slot.IsBreak)
                    {
                        row.Add(slot.SlotName);
                        continue;
                    }

                    var cellEntries = entries
                        .Where(e => e.DayOfWeek == day && e.PeriodSlotId == slot.PeriodSlotId)
                        .OrderBy(e => e.LabBatchCode)
                        .ToArray();

                    if (cellEntries.Length == 0)
                    {
                        row.Add("-");
                    }
                    else
                    {
                        var lines = cellEntries.Select(e => FormatPdfCell(e, normalizedView));
                        row.Add(string.Join("\n", lines));
                    }
                }

                rows.Add(row);
            }

            var yearCode = entries.FirstOrDefault()?.YearCode ?? "Current Academic Term";
            var pdfBytes = _pdfRenderer.RenderDocument(new PdfDocumentRequest
            {
                InstitutionName = "Vidyasagar Institute of Technology and Management (VITM Kolkata)",
                Title = title,
                Subtitle = $"Academic Year: {yearCode} | View: {normalizedView.ToUpperInvariant()} | Entries: {entries.Count}",
                GeneratedBy = _currentUser?.Username ?? "CMS Timetable Engine",
                BodyParagraphs = entries.Count == 0
                    ? new[] { "No active classes scheduled for the selected filter." }
                    : Array.Empty<string>(),
                Columns = columns,
                Rows = rows,
                FooterNote = $"Generated on {DateTimeOffset.UtcNow:dd-MMM-yyyy HH:mm} UTC | Module 06 Timetable"
            });

            await TryAuditAsync(
                "EXPORT_TIMETABLE_PDF",
                "tt.TimetableEntries",
                $"{normalizedView}:{targetId}",
                new { ViewType = normalizedView, TargetId = targetId, AcademicYearId = academicYearId, SemesterNumber = semesterNumber, EntryCount = entries.Count },
                cancellationToken).ConfigureAwait(false);

            return pdfBytes;
        }

        public async Task<IReadOnlyList<TimetableSubstituteDto>> ListSubstitutesAsync(
            long? academicYearId = null,
            long? departmentId = null,
            long? originalFacultyId = null,
            long? substituteFacultyId = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            string? status = null,
            CancellationToken cancellationToken = default)
        {
            var effectiveDeptId = departmentId;
            if (IsAuthenticatedCaller() && !IsAdminOrRegistrarOrPrincipal())
            {
                if (_currentUser!.IsInRole(SecurityConstants.HOD))
                {
                    effectiveDeptId = ResolveDepartmentScope(departmentId);
                }
                else if (_currentUser.IsInRole(SecurityConstants.FACULTY))
                {
                    var ownFacultyId = await EnforceFacultySelfScopeAsync(null, cancellationToken).ConfigureAwait(false);
                    var allSubs = await _repository
                        .ListSubstitutesAsync(academicYearId, effectiveDeptId, originalFacultyId, substituteFacultyId, fromDate, toDate, status, cancellationToken)
                        .ConfigureAwait(false);

                    return allSubs
                        .Where(s => s.OriginalFacultyId == ownFacultyId || s.SubstituteFacultyId == ownFacultyId)
                        .ToArray();
                }
                else
                {
                    throw new UnauthorizedAccessException("You are not authorized to view substitute faculty arrangements.");
                }
            }

            return await _repository
                .ListSubstitutesAsync(academicYearId, effectiveDeptId, originalFacultyId, substituteFacultyId, fromDate, toDate, status, cancellationToken)
                .ConfigureAwait(false);
        }

        public async Task<IReadOnlyList<AvailableSubstituteDto>> ListAvailableSubstitutesAsync(
            long timetableEntryId,
            DateTime substitutionDate,
            CancellationToken cancellationToken = default)
        {
            if (timetableEntryId <= 0)
            {
                throw new ArgumentException("Valid TimetableEntryId is required.", nameof(timetableEntryId));
            }

            var entry = await _repository.GetEntryByIdAsync(timetableEntryId, cancellationToken).ConfigureAwait(false);
            if (entry == null || !entry.IsActive)
            {
                throw new KeyNotFoundException($"Active timetable entry {timetableEntryId} was not found.");
            }

            EnsureHodDepartmentAccess(entry.DepartmentId, "HOD can query available substitutes only within their own department.");

            var isoDay = ToIsoDayOfWeek(substitutionDate.Date);
            if (isoDay != entry.DayOfWeek)
            {
                throw new ArgumentException(
                    $"Date {substitutionDate:dd-MMM-yyyy} ({TimetableEntityConstants.GetDayName(isoDay)}) does not match timetable entry day ({entry.DayName}).",
                    nameof(substitutionDate));
            }

            return await _repository.ListAvailableSubstitutesAsync(timetableEntryId, substitutionDate.Date, cancellationToken).ConfigureAwait(false);
        }

        public async Task<long> AssignSubstituteAsync(
            AssignSubstituteRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (request.TimetableEntryId <= 0 || request.SubstituteFacultyId <= 0)
            {
                throw new ArgumentException("Valid TimetableEntryId and SubstituteFacultyId are required.", nameof(request));
            }

            if (request.SubstitutionDate == default)
            {
                throw new ArgumentException("SubstitutionDate is required.", nameof(request));
            }

            var targetDate = request.SubstitutionDate.Date;
            var entry = await _repository.GetEntryByIdAsync(request.TimetableEntryId, cancellationToken).ConfigureAwait(false);
            if (entry == null || !entry.IsActive)
            {
                throw new KeyNotFoundException($"Active timetable entry {request.TimetableEntryId} was not found.");
            }

            EnsureHodDepartmentAccess(entry.DepartmentId, "HOD can assign substitutes only for classes in their own department.");

            if (request.SubstituteFacultyId == entry.FacultyId)
            {
                throw new ArgumentException("SubstituteFacultyId cannot be the same as the scheduled faculty.", nameof(request));
            }

            var isoDay = ToIsoDayOfWeek(targetDate);
            if (isoDay != entry.DayOfWeek)
            {
                throw new ArgumentException(
                    $"SubstitutionDate {targetDate:dd-MMM-yyyy} ({TimetableEntityConstants.GetDayName(isoDay)}) does not match the entry's scheduled day ({entry.DayName}).",
                    nameof(request));
            }

            if ((entry.EffectiveFrom.HasValue && targetDate < entry.EffectiveFrom.Value.Date)
                || (entry.EffectiveTo.HasValue && targetDate > entry.EffectiveTo.Value.Date))
            {
                throw new ArgumentException("SubstitutionDate falls outside the effective date range of the timetable entry.", nameof(request));
            }

            // 1. Verify original faculty has an Approved leave in fac.FacultyLeaveRequests covering targetDate.
            var origLeaves = await _facultyRepository
                .ListLeaveRequestsAsync(
                    facultyId: entry.FacultyId,
                    fromDate: targetDate,
                    toDate: targetDate,
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            var approvedLeave = origLeaves.FirstOrDefault(lr =>
                string.Equals(lr.Status, "Approved", StringComparison.OrdinalIgnoreCase)
                && lr.FromDate.Date <= targetDate
                && lr.ToDate.Date >= targetDate
                && (!request.LeaveRequestId.HasValue || lr.LeaveRequestId == request.LeaveRequestId.Value));

            if (approvedLeave == null)
            {
                throw new InvalidOperationException(
                    $"Faculty {entry.FacultyName} does not have an Approved leave request covering {targetDate:dd-MMM-yyyy}.");
            }

            // 2. Verify substitute faculty exists and is Active.
            var substituteProfile = await _facultyRepository
                .GetProfileByIdAsync(facultyId: request.SubstituteFacultyId, cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            if (substituteProfile == null)
            {
                throw new KeyNotFoundException($"Substitute faculty profile {request.SubstituteFacultyId} was not found.");
            }

            if (!string.Equals(substituteProfile.EmploymentStatus, "Active", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Substitute faculty {substituteProfile.FullName} is '{substituteProfile.EmploymentStatus}' and not Active.");
            }

            // 3. Ensure substitute faculty is not themselves on approved/HOD-approved leave on targetDate.
            var subLeaves = await _facultyRepository
                .ListLeaveRequestsAsync(
                    facultyId: request.SubstituteFacultyId,
                    fromDate: targetDate,
                    toDate: targetDate,
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            var subOnLeave = subLeaves.FirstOrDefault(lr =>
                (string.Equals(lr.Status, "Approved", StringComparison.OrdinalIgnoreCase)
                 || string.Equals(lr.Status, "HodApproved", StringComparison.OrdinalIgnoreCase))
                && lr.FromDate.Date <= targetDate
                && lr.ToDate.Date >= targetDate);

            if (subOnLeave != null)
            {
                throw new TimetableClashException(
                    $"Substitute faculty {substituteProfile.FullName} is on {subOnLeave.Status} leave on {targetDate:dd-MMM-yyyy}.",
                    new[]
                    {
                        new TimetableClashItemDto
                        {
                            ClashType = TimetableEntityConstants.ClashSubstituteSlot,
                            Description = $"{substituteProfile.FullName} is on {subOnLeave.Status} leave on {targetDate:dd-MMM-yyyy}."
                        }
                    });
            }

            // 4. Verify substitute faculty has no regular scheduled class overlapping this time slot (including concurrent odd/even semesters).
            var subRegularClasses = await _repository
                .ListEntriesAsync(
                    academicYearId: entry.AcademicYearId,
                    semesterNumber: null,
                    facultyId: request.SubstituteFacultyId,
                    dayOfWeek: entry.DayOfWeek,
                    activeOnly: true,
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            var regularSlotClash = subRegularClasses.FirstOrDefault(e =>
                e.TimetableEntryId != entry.TimetableEntryId
                && (e.SemesterNumber % 2) == (entry.SemesterNumber % 2)
                && TimesOverlap(e, entry.PeriodSlotId, entry.StartTime, entry.EndTime)
                && (!e.EffectiveFrom.HasValue || e.EffectiveFrom.Value.Date <= targetDate)
                && (!e.EffectiveTo.HasValue || e.EffectiveTo.Value.Date >= targetDate));

            if (regularSlotClash != null)
            {
                var desc = $"Substitute faculty {substituteProfile.FullName} already teaches {regularSlotClash.CourseCode} ({regularSlotClash.ProgramCode}-{regularSlotClash.SectionCode}) during {regularSlotClash.SlotCode}.";
                throw new TimetableClashException(
                    desc,
                    new[]
                    {
                        new TimetableClashItemDto
                        {
                            ClashType = TimetableEntityConstants.ClashSubstituteSlot,
                            ConflictingEntryId = regularSlotClash.TimetableEntryId,
                            Description = desc
                        }
                    });
            }

            // 5. Verify substitute faculty is not already covering another overlapping substitute arrangement on targetDate.
            var subExistingArrangements = await _repository
                .ListSubstitutesAsync(
                    substituteFacultyId: request.SubstituteFacultyId,
                    fromDate: targetDate,
                    toDate: targetDate,
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            var arrangementClash = subExistingArrangements.FirstOrDefault(s =>
                s.SubstitutionDate.Date == targetDate
                && s.TimetableEntryId != entry.TimetableEntryId
                && (string.Equals(s.Status, "Assigned", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(s.Status, "Confirmed", StringComparison.OrdinalIgnoreCase))
                && (s.PeriodSlotId == entry.PeriodSlotId
                    || (s.EndTime > s.StartTime && entry.EndTime > entry.StartTime && s.StartTime < entry.EndTime && s.EndTime > entry.StartTime)));

            if (arrangementClash != null)
            {
                var desc = $"Substitute faculty {substituteProfile.FullName} is already assigned as substitute for {arrangementClash.CourseCode} on {targetDate:dd-MMM-yyyy} ({arrangementClash.SlotCode}).";
                throw new TimetableClashException(
                    desc,
                    new[]
                    {
                        new TimetableClashItemDto
                        {
                            ClashType = TimetableEntityConstants.ClashSubstituteSlot,
                            ConflictingEntryId = arrangementClash.TimetableEntryId,
                            Description = desc
                        }
                    });
            }

            request.Remarks = string.IsNullOrWhiteSpace(request.Remarks) ? null : request.Remarks.Trim();

            var assignmentId = await _repository
                .AssignSubstituteAsync(request, approvedLeave.LeaveRequestId, _currentUser?.UserId, cancellationToken)
                .ConfigureAwait(false);

            await TryAuditAsync("ASSIGN_SUBSTITUTE", "tt.TimetableSubstitutes", assignmentId, request, cancellationToken).ConfigureAwait(false);

            if (!string.IsNullOrWhiteSpace(substituteProfile.Email))
            {
                await TryNotifyAsync(
                    "TIMETABLE_SUBSTITUTE_ASSIGNED",
                    substituteProfile.Email,
                    $"Substitute Class Assignment: {entry.CourseCode} on {targetDate:dd-MMM-yyyy}",
                    new
                    {
                        SubstituteAssignmentId = assignmentId,
                        SubstitutionDate = targetDate.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture),
                        entry.CourseCode,
                        entry.CourseTitle,
                        Section = $"{entry.ProgramCode}-{entry.SectionCode}",
                        Slot = $"{entry.SlotCode} ({entry.StartTime:hh\\:mm}-{entry.EndTime:hh\\:mm})",
                        Room = entry.RoomCode,
                        OriginalFaculty = entry.FacultyName,
                        SubstituteFaculty = substituteProfile.FullName
                    },
                    cancellationToken).ConfigureAwait(false);
            }

            return assignmentId;
        }

        public async Task<int> UpdateSubstituteStatusAsync(
            long substituteAssignmentId,
            UpdateSubstituteStatusRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (substituteAssignmentId <= 0)
            {
                throw new ArgumentException("Valid SubstituteAssignmentId is required.", nameof(substituteAssignmentId));
            }

            var targetStatus = NormalizeSubstituteUpdateStatus(request.Status);
            var existing = await _repository.GetSubstituteByIdAsync(substituteAssignmentId, cancellationToken).ConfigureAwait(false);
            if (existing == null)
            {
                throw new KeyNotFoundException($"Substitute assignment {substituteAssignmentId} was not found.");
            }

            if (IsAuthenticatedCaller() && !IsAdminOrRegistrar())
            {
                if (_currentUser!.IsInRole(SecurityConstants.HOD))
                {
                    EnsureHodDepartmentAccess(existing.DepartmentId, "HOD can update substitute arrangements only within their own department.");
                }
                else if (_currentUser.IsInRole(SecurityConstants.FACULTY))
                {
                    var ownFacultyId = await EnforceFacultySelfScopeAsync(null, cancellationToken).ConfigureAwait(false);
                    if (existing.SubstituteFacultyId != ownFacultyId || string.Equals(targetStatus, "Cancelled", StringComparison.Ordinal))
                    {
                        throw new UnauthorizedAccessException("Substitute faculty can only confirm or complete their own assigned arrangement.");
                    }
                }
                else
                {
                    throw new UnauthorizedAccessException("You are not authorized to update substitute arrangement status.");
                }
            }

            var remarks = string.IsNullOrWhiteSpace(request.Remarks) ? null : request.Remarks.Trim();
            var updated = await _repository
                .UpdateSubstituteStatusAsync(substituteAssignmentId, targetStatus, remarks, cancellationToken)
                .ConfigureAwait(false);

            await TryAuditAsync(
                $"SUBSTITUTE_{targetStatus.ToUpperInvariant()}",
                "tt.TimetableSubstitutes",
                substituteAssignmentId,
                new { Status = targetStatus, Remarks = remarks },
                cancellationToken).ConfigureAwait(false);

            return updated;
        }

        private static List<TimetableClashItemDto> EvaluateFourWayClashes(
            UpsertTimetableEntryRequest candidate,
            PeriodSlotDto? candidateSlot,
            IReadOnlyList<TimetableEntryDto> sameDayEntries)
        {
            var clashes = new List<TimetableClashItemDto>();
            var normBatch = NormalizeLabBatch(candidate.LabBatchCode);
            var normElective = string.IsNullOrWhiteSpace(candidate.ElectiveGroupCode)
                ? null
                : candidate.ElectiveGroupCode.Trim().ToUpperInvariant();

            foreach (var existing in sameDayEntries)
            {
                if (!existing.IsActive)
                {
                    continue;
                }

                if (candidate.TimetableEntryId.HasValue && existing.TimetableEntryId == candidate.TimetableEntryId.Value)
                {
                    continue;
                }

                if (existing.AcademicYearId != candidate.AcademicYearId
                    || existing.DayOfWeek != candidate.DayOfWeek)
                {
                    continue;
                }

                bool sameConcurrentTerm = (existing.SemesterNumber % 2) == (candidate.SemesterNumber % 2);
                bool sameSemester = existing.SemesterNumber == candidate.SemesterNumber;
                if (!sameConcurrentTerm && !sameSemester)
                {
                    continue;
                }

                if (!OverlapsPeriodWindow(existing, candidate.PeriodSlotId, candidateSlot))
                {
                    continue;
                }

                if (!EffectiveDatesOverlap(candidate.EffectiveFrom, candidate.EffectiveTo, existing.EffectiveFrom, existing.EffectiveTo))
                {
                    continue;
                }

                // 1. Faculty clash (across concurrent odd/even semesters)
                if (sameConcurrentTerm && existing.FacultyId == candidate.FacultyId)
                {
                    clashes.Add(new TimetableClashItemDto
                    {
                        ClashType = TimetableEntityConstants.ClashFaculty,
                        ConflictingEntryId = existing.TimetableEntryId,
                        Description = $"Faculty clash: {DescribeSlot(existing)} already assigns faculty {DisplayName(existing.FacultyName, existing.FacultyId)} to {DisplayCourseSection(existing)}."
                    });
                }

                // 2. Room clash (across concurrent odd/even semesters)
                if (sameConcurrentTerm && existing.RoomId == candidate.RoomId)
                {
                    clashes.Add(new TimetableClashItemDto
                    {
                        ClashType = TimetableEntityConstants.ClashRoom,
                        ConflictingEntryId = existing.TimetableEntryId,
                        Description = $"Room clash: {DescribeSlot(existing)} already occupies room {DisplayName(existing.RoomCode, existing.RoomId)} for {DisplayCourseSection(existing)}."
                    });
                }

                // 3. Section + Lab Batch A/B/C split clash
                if (sameSemester && existing.SectionId == candidate.SectionId && LabBatchesConflict(existing.LabBatchCode, normBatch))
                {
                    clashes.Add(new TimetableClashItemDto
                    {
                        ClashType = TimetableEntityConstants.ClashSectionBatch,
                        ConflictingEntryId = existing.TimetableEntryId,
                        Description = $"Section/Batch clash: {DescribeSlot(existing)} already schedules {DisplayCourseSection(existing)} (Batch {existing.LabBatchCode}) overlapping requested Batch {normBatch}."
                    });
                }

                // 4. Open-Elective Cohort clash
                if (sameSemester
                    && normElective != null
                    && !string.IsNullOrWhiteSpace(existing.ElectiveGroupCode)
                    && string.Equals(existing.ElectiveGroupCode.Trim(), normElective, StringComparison.OrdinalIgnoreCase))
                {
                    clashes.Add(new TimetableClashItemDto
                    {
                        ClashType = TimetableEntityConstants.ClashElectiveCohort,
                        ConflictingEntryId = existing.TimetableEntryId,
                        Description = $"Open-elective cohort clash: {DescribeSlot(existing)} already schedules elective group '{normElective}' ({DisplayCourseSection(existing)})."
                    });
                }
            }

            return clashes;
        }

        private static bool OverlapsPeriodWindow(
            TimetableEntryDto existing,
            long candidatePeriodSlotId,
            PeriodSlotDto? candidateSlot)
        {
            if (candidateSlot != null && existing.EndTime > existing.StartTime && candidateSlot.EndTime > candidateSlot.StartTime)
            {
                return existing.StartTime < candidateSlot.EndTime && existing.EndTime > candidateSlot.StartTime;
            }

            return existing.PeriodSlotId == candidatePeriodSlotId;
        }

        private static bool TimesOverlap(
            TimetableEntryDto existing,
            long targetPeriodSlotId,
            TimeSpan targetStart,
            TimeSpan targetEnd)
        {
            if (existing.EndTime > existing.StartTime && targetEnd > targetStart)
            {
                return existing.StartTime < targetEnd && existing.EndTime > targetStart;
            }

            return existing.PeriodSlotId == targetPeriodSlotId;
        }

        private static bool EffectiveDatesOverlap(
            DateTime? startA,
            DateTime? endA,
            DateTime? startB,
            DateTime? endB)
        {
            if (startA.HasValue && endB.HasValue && endB.Value.Date < startA.Value.Date)
            {
                return false;
            }

            if (endA.HasValue && startB.HasValue && startB.Value.Date > endA.Value.Date)
            {
                return false;
            }

            return true;
        }

        private static bool LabBatchesConflict(string existingBatch, string candidateBatch)
        {
            var left = NormalizeLabBatch(existingBatch);
            var right = NormalizeLabBatch(candidateBatch);

            if (string.Equals(left, "ALL", StringComparison.Ordinal)
                || string.Equals(right, "ALL", StringComparison.Ordinal))
            {
                return true;
            }

            return string.Equals(left, right, StringComparison.Ordinal);
        }

        private static string FormatPdfCell(TimetableEntryDto entry, string viewType)
        {
            var batchTag = string.Equals(entry.LabBatchCode, "ALL", StringComparison.OrdinalIgnoreCase)
                ? string.Empty
                : $" [Batch {entry.LabBatchCode}]";
            var electiveTag = string.IsNullOrWhiteSpace(entry.ElectiveGroupCode)
                ? string.Empty
                : $" [{entry.ElectiveGroupCode}]";

            return viewType switch
            {
                "faculty" => $"{entry.CourseCode}{batchTag}{electiveTag} ({entry.ProgramCode}-{entry.SectionCode}, {entry.RoomCode})",
                "room" => $"{entry.CourseCode}{batchTag}{electiveTag} ({entry.ProgramCode}-{entry.SectionCode}, {entry.FacultyName})",
                _ => $"{entry.CourseCode}{batchTag}{electiveTag} ({entry.FacultyName}, {entry.RoomCode})"
            };
        }

        private static string DescribeSlot(TimetableEntryDto entry)
        {
            var slotLabel = string.IsNullOrWhiteSpace(entry.SlotCode) ? $"Slot #{entry.PeriodSlotId}" : entry.SlotCode;
            return $"{TimetableEntityConstants.GetDayName(entry.DayOfWeek)} {slotLabel}";
        }

        private static string DisplayCourseSection(TimetableEntryDto entry)
        {
            var course = string.IsNullOrWhiteSpace(entry.CourseCode) ? $"Course #{entry.CourseId}" : entry.CourseCode;
            var section = string.IsNullOrWhiteSpace(entry.SectionCode)
                ? $"Section #{entry.SectionId}"
                : $"{entry.ProgramCode}-{entry.SectionCode}";
            return $"{course} ({section})";
        }

        private static string DisplayName(string? name, long id)
        {
            return string.IsNullOrWhiteSpace(name) ? $"#{id}" : name;
        }

        private static void ValidateEntryFields(UpsertTimetableEntryRequest request)
        {
            if (request.AcademicYearId <= 0
                || request.SectionId <= 0
                || request.CourseId <= 0
                || request.FacultyId <= 0
                || request.RoomId <= 0
                || request.PeriodSlotId <= 0)
            {
                throw new ArgumentException(
                    "Valid AcademicYearId, SectionId, CourseId, FacultyId, RoomId, and PeriodSlotId are required.",
                    nameof(request));
            }

            if (request.SemesterNumber < 1 || request.SemesterNumber > 12)
            {
                throw new ArgumentException("SemesterNumber must be between 1 and 12.", nameof(request));
            }

            if (request.DayOfWeek < 1 || request.DayOfWeek > 7)
            {
                throw new ArgumentException("DayOfWeek must be between 1 (Monday) and 7 (Sunday).", nameof(request));
            }

            if (!IsAllowedValue(request.SessionType, TimetableEntityConstants.SessionTypes))
            {
                throw new ArgumentException($"Invalid SessionType '{request.SessionType}'.", nameof(request));
            }

            var batch = string.IsNullOrWhiteSpace(request.LabBatchCode) ? "ALL" : request.LabBatchCode.Trim();
            if (!IsAllowedValue(batch, TimetableEntityConstants.LabBatchCodes))
            {
                throw new ArgumentException("LabBatchCode must be ALL, A, B, or C.", nameof(request));
            }

            if (request.EffectiveFrom.HasValue
                && request.EffectiveTo.HasValue
                && request.EffectiveTo.Value.Date < request.EffectiveFrom.Value.Date)
            {
                throw new ArgumentException("EffectiveTo cannot be earlier than EffectiveFrom.", nameof(request));
            }
        }

        private static string NormalizeLabBatch(string? batchCode)
        {
            if (string.IsNullOrWhiteSpace(batchCode))
            {
                return "ALL";
            }

            var trimmed = batchCode.Trim().ToUpperInvariant();
            if (!TimetableEntityConstants.LabBatchCodes.Contains(trimmed, StringComparer.Ordinal))
            {
                throw new ArgumentException("LabBatchCode must be ALL, A, B, or C.", nameof(batchCode));
            }

            return trimmed;
        }

        private static string NormalizeWorkingDaysCsv(string? workingDaysCsv)
        {
            if (string.IsNullOrWhiteSpace(workingDaysCsv))
            {
                return "1,2,3,4,5,6";
            }

            var days = new SortedSet<int>();
            var tokens = workingDaysCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var token in tokens)
            {
                if (!int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out var day) || day < 1 || day > 7)
                {
                    throw new ArgumentException("WorkingDaysCsv must contain comma-separated day numbers between 1 and 7.", nameof(workingDaysCsv));
                }

                days.Add(day);
            }

            if (days.Count == 0)
            {
                throw new ArgumentException("At least one working day (1-7) is required.", nameof(workingDaysCsv));
            }

            return string.Join(",", days.Select(d => d.ToString(CultureInfo.InvariantCulture)));
        }

        private static bool IsWorkingDay(string? workingDaysCsv, int dayOfWeek)
        {
            if (string.IsNullOrWhiteSpace(workingDaysCsv))
            {
                return true;
            }

            var tokens = workingDaysCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            return tokens.Any(t => int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out var d) && d == dayOfWeek);
        }

        private static int ToIsoDayOfWeek(DateTime date)
        {
            return date.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)date.DayOfWeek;
        }

        private static string NormalizeSubstituteUpdateStatus(string status)
        {
            if (string.Equals(status, "Confirmed", StringComparison.OrdinalIgnoreCase))
            {
                return "Confirmed";
            }

            if (string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase))
            {
                return "Completed";
            }

            if (string.Equals(status, "Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                return "Cancelled";
            }

            throw new ArgumentException("Substitute update status must be Confirmed, Completed, or Cancelled.", nameof(status));
        }

        private static string NormalizeCanonical(string value, IReadOnlyList<string> allowed)
        {
            var match = allowed.FirstOrDefault(item => string.Equals(item, value.Trim(), StringComparison.OrdinalIgnoreCase));
            return match ?? value.Trim();
        }

        private static bool IsAllowedValue(string? value, IReadOnlyList<string> allowed)
        {
            return !string.IsNullOrWhiteSpace(value)
                && allowed.Any(item => string.Equals(item, value.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        private static void EnsureRequired(string? value, string fieldName)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException($"{fieldName} is required.", fieldName);
            }
        }

        private bool IsAuthenticatedCaller() => _currentUser?.IsAuthenticated == true;

        private bool IsAdminOrRegistrar() => _currentUser != null && _currentUser.HasAnyRole(
            SecurityConstants.SUPER_ADMIN,
            SecurityConstants.REGISTRAR);

        private bool IsAdminOrRegistrarOrPrincipal() => _currentUser != null && _currentUser.HasAnyRole(
            SecurityConstants.SUPER_ADMIN,
            SecurityConstants.PRINCIPAL,
            SecurityConstants.REGISTRAR);

        private long? ResolveDepartmentScope(long? requestedDepartmentId)
        {
            if (_currentUser?.DepartmentId is long userDeptId)
            {
                if (requestedDepartmentId.HasValue && requestedDepartmentId.Value != userDeptId)
                {
                    throw new UnauthorizedAccessException("Access is restricted to your assigned department.");
                }

                return userDeptId;
            }

            return requestedDepartmentId;
        }

        private void EnsureHodDepartmentAccess(long targetDepartmentId, string message)
        {
            if (IsAuthenticatedCaller()
                && !IsAdminOrRegistrarOrPrincipal()
                && _currentUser!.IsInRole(SecurityConstants.HOD)
                && _currentUser.DepartmentId.HasValue
                && _currentUser.DepartmentId.Value != targetDepartmentId)
            {
                throw new UnauthorizedAccessException(message);
            }
        }

        private async Task<long> EnforceFacultySelfScopeAsync(long? requestedFacultyId, CancellationToken cancellationToken)
        {
            long? ownFacultyId = _currentUser?.FacultyId;
            if (!ownFacultyId.HasValue && _currentUser?.UserId is long userId)
            {
                var profile = await _facultyRepository.GetProfileByIdAsync(userId: userId, cancellationToken: cancellationToken).ConfigureAwait(false);
                ownFacultyId = profile?.FacultyId;
            }

            if (!ownFacultyId.HasValue)
            {
                throw new UnauthorizedAccessException("Faculty profile identity could not be resolved for the current user.");
            }

            if (requestedFacultyId.HasValue && requestedFacultyId.Value != ownFacultyId.Value)
            {
                throw new UnauthorizedAccessException("Faculty members can access only their own timetable records.");
            }

            return ownFacultyId.Value;
        }

        private Task TryAuditAsync(
            string action,
            string entityName,
            long entityId,
            object payload,
            CancellationToken cancellationToken)
        {
            return TryAuditAsync(action, entityName, entityId.ToString(CultureInfo.InvariantCulture), payload, cancellationToken);
        }

        private async Task TryAuditAsync(
            string action,
            string entityName,
            string entityId,
            object payload,
            CancellationToken cancellationToken)
        {
            if (_auditService == null)
            {
                return;
            }

            await _auditService.WriteAsync(new AuditLogWriteRequest
            {
                UserId = _currentUser?.UserId,
                Action = action,
                EntityName = entityName,
                EntityId = entityId,
                NewValuesJson = JsonSerializer.Serialize(payload),
                IpAddress = _currentUser?.IpAddress,
                CorrelationId = _currentUser?.CorrelationId
            }, cancellationToken).ConfigureAwait(false);
        }

        private async Task TryNotifyAsync(
            string jobType,
            string recipient,
            string subject,
            object payload,
            CancellationToken cancellationToken)
        {
            if (_notificationDispatcher == null)
            {
                return;
            }

            await _notificationDispatcher.EnqueueAsync(new NotificationDispatchRequest
            {
                JobType = jobType,
                Channel = "EMAIL",
                Recipient = recipient,
                Subject = subject,
                PayloadJson = JsonSerializer.Serialize(payload),
                CorrelationId = _currentUser?.CorrelationId
            }, cancellationToken).ConfigureAwait(false);
        }
    }
}
