// Author: Anushka
// Date: 2026-12-03
// Purpose: Implements period roll-call capture, edit window & HOD override audit, 168h cooldown alerts, condonation, and biometric debounce.

using System.Globalization;
using System.Text.Json;
using CMS.Business.Common;
using CMS.DataAccess.Attendance;
using CMS.DataAccess.Timetable;
using CMS.Models.Attendance;
using CMS.Models.Common;
using Microsoft.Extensions.Options;

namespace CMS.Business.Attendance
{
    public sealed class AttendanceService : IAttendanceService
    {
        private readonly IAttendanceRepository _repository;
        private readonly ITimetableRepository _timetableRepository;
        private readonly IExcelExporter _excelExporter;
        private readonly ICurrentUserContext? _currentUser;
        private readonly IAuditService? _auditService;
        private readonly INotificationDispatcher? _notificationDispatcher;
        private readonly AttendanceOptions _options;

        public AttendanceService(
            IAttendanceRepository repository,
            ITimetableRepository timetableRepository,
            IExcelExporter excelExporter,
            ICurrentUserContext? currentUser = null,
            IAuditService? auditService = null,
            INotificationDispatcher? notificationDispatcher = null,
            IOptions<AttendanceOptions>? options = null)
        {
            ArgumentNullException.ThrowIfNull(repository);
            ArgumentNullException.ThrowIfNull(timetableRepository);
            ArgumentNullException.ThrowIfNull(excelExporter);

            _repository = repository;
            _timetableRepository = timetableRepository;
            _excelExporter = excelExporter;
            _currentUser = currentUser;
            _auditService = auditService;
            _notificationDispatcher = notificationDispatcher;
            _options = options?.Value ?? new AttendanceOptions();
        }

        public Task<IReadOnlyList<StudentRosterItemDto>> ListRosterBySectionAsync(
            long academicYearId,
            long sectionId,
            string? labBatchCode = null,
            CancellationToken cancellationToken = default)
        {
            EnsureStaffReader();
            return _repository.ListRosterBySectionAsync(academicYearId, sectionId, labBatchCode, cancellationToken);
        }

        public Task<IReadOnlyList<AttendanceSessionSummaryDto>> ListSessionsAsync(
            long? academicYearId = null,
            long? sectionId = null,
            long? courseId = null,
            long? facultyId = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            CancellationToken cancellationToken = default)
        {
            EnsureStaffReader();

            if (_currentUser != null && IsFacultyOnly())
            {
                if (!_currentUser.FacultyId.HasValue)
                {
                    throw new UnauthorizedAccessException("Faculty profile link is required to view attendance sessions.");
                }
                facultyId = _currentUser.FacultyId.Value;
            }

            return _repository.ListSessionsAsync(academicYearId, sectionId, courseId, facultyId, fromDate, toDate, cancellationToken);
        }

        public async Task<AttendanceSessionDetailDto> GetSessionDetailAsync(long sessionId, CancellationToken cancellationToken = default)
        {
            EnsureStaffReader();
            if (sessionId <= 0)
            {
                throw new ArgumentException("Valid SessionId is required.", nameof(sessionId));
            }

            var header = await _repository.GetSessionByIdAsync(sessionId, cancellationToken).ConfigureAwait(false);
            if (header == null)
            {
                throw new KeyNotFoundException($"Attendance session {sessionId} was not found.");
            }

            if (_currentUser != null && IsFacultyOnly() && _currentUser.FacultyId != header.FacultyId)
            {
                throw new UnauthorizedAccessException("You may only view attendance sessions assigned to you.");
            }

            var records = await _repository.ListSessionRecordsAsync(sessionId, cancellationToken).ConfigureAwait(false);
            return new AttendanceSessionDetailDto
            {
                Session = header,
                Records = records.ToList()
            };
        }

        public async Task<CapturePeriodAttendanceResultDto> CapturePeriodAttendanceAsync(
            CapturePeriodAttendanceRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureAttendanceMarker();

            if (request.TimetableEntryId <= 0)
            {
                throw new ArgumentException("Valid TimetableEntryId is required.", nameof(request));
            }

            if (request.Markings == null || request.Markings.Count == 0)
            {
                throw new ArgumentException("At least one student attendance marking is required.", nameof(request));
            }

            var entry = await _timetableRepository
                .GetEntryByIdAsync(request.TimetableEntryId, cancellationToken)
                .ConfigureAwait(false);
            if (entry == null || !entry.IsActive)
            {
                throw new KeyNotFoundException($"Active timetable entry {request.TimetableEntryId} was not found.");
            }

            if (_currentUser != null && IsFacultyOnly() && _currentUser.FacultyId != entry.FacultyId)
            {
                var substitutes = await _timetableRepository.ListSubstitutesAsync(
                    academicYearId: entry.AcademicYearId,
                    substituteFacultyId: _currentUser.FacultyId,
                    fromDate: request.AttendanceDate.Date,
                    toDate: request.AttendanceDate.Date,
                    cancellationToken: cancellationToken).ConfigureAwait(false);

                var isAssignedSubstitute = substitutes != null && substitutes.Any(s =>
                    s.TimetableEntryId == entry.TimetableEntryId
                    && s.SubstituteFacultyId == _currentUser.FacultyId
                    && s.SubstitutionDate.Date == request.AttendanceDate.Date
                    && (string.Equals(s.Status, "Assigned", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(s.Status, "Confirmed", StringComparison.OrdinalIgnoreCase)));

                if (!isAssignedSubstitute)
                {
                    throw new UnauthorizedAccessException("Faculty may only capture attendance for their own scheduled classes or approved substitute sessions.");
                }
            }

            if (_currentUser != null && IsHodOnly() && _currentUser.DepartmentId.HasValue && entry.DepartmentId != _currentUser.DepartmentId.Value)
            {
                throw new UnauthorizedAccessException("HOD override/capture is restricted to your department.");
            }

            var existingSessions = await _repository.ListSessionsAsync(
                entry.AcademicYearId,
                entry.SectionId,
                entry.CourseId,
                entry.FacultyId,
                request.AttendanceDate.Date,
                request.AttendanceDate.Date,
                cancellationToken).ConfigureAwait(false);

            var existing = existingSessions.FirstOrDefault(s => s.TimetableEntryId == request.TimetableEntryId);
            var nowUtc = DateTime.UtcNow;

            if (request.IsHodOverride)
            {
                if (!CanApproveOverride())
                {
                    throw new UnauthorizedAccessException("Only HOD or Principal can submit an attendance override.");
                }

                if (string.IsNullOrWhiteSpace(request.OverrideReason))
                {
                    throw new InvalidOperationException("Provide an OverrideReason when HOD/Principal override is selected.");
                }
            }

            if (existing != null && (existing.IsLocked || existing.EditWindowExpiresAtUtc < nowUtc))
            {
                if (!CanApproveOverride())
                {
                    throw new UnauthorizedAccessException("Attendance edit window has expired; HOD or Principal override is required.");
                }

                if (!request.IsHodOverride || string.IsNullOrWhiteSpace(request.OverrideReason))
                {
                    throw new InvalidOperationException("Edit window has expired. Provide IsHodOverride = true and an OverrideReason.");
                }
            }

            var sanitizedMarkings = new List<StudentAttendanceMarkInput>(request.Markings.Count);
            var seenStudents = new HashSet<long>();
            foreach (var mark in request.Markings)
            {
                if (mark.StudentId <= 0 || string.IsNullOrWhiteSpace(mark.EnrolmentNo) || string.IsNullOrWhiteSpace(mark.StudentName))
                {
                    throw new ArgumentException("Each student marking requires StudentId, EnrolmentNo, and StudentName.", nameof(request));
                }

                if (!seenStudents.Add(mark.StudentId))
                {
                    throw new ArgumentException($"Duplicate StudentId {mark.StudentId} in markings payload.", nameof(request));
                }

                var status = (mark.Status ?? string.Empty).Trim().ToUpperInvariant();
                if (!AttendanceConstants.ValidStatuses.Contains(status, StringComparer.Ordinal))
                {
                    throw new ArgumentException($"Invalid attendance status '{mark.Status}'. Allowed: P, A, L, O.", nameof(request));
                }

                sanitizedMarkings.Add(new StudentAttendanceMarkInput
                {
                    StudentId = mark.StudentId,
                    EnrolmentNo = mark.EnrolmentNo.Trim().ToUpperInvariant(),
                    StudentName = mark.StudentName.Trim(),
                    Status = status,
                    Remarks = string.IsNullOrWhiteSpace(mark.Remarks) ? null : mark.Remarks.Trim()
                });
            }

            var editHours = _options.EditWindowHours > 0 ? _options.EditWindowHours : 24;
            var expiresAtUtc = existing?.EditWindowExpiresAtUtc ?? nowUtc.AddHours(editHours);

            var sessionId = await _repository.SaveSessionMarkingsAsync(
                request.TimetableEntryId,
                request.AttendanceDate.Date,
                expiresAtUtc,
                _currentUser?.UserId,
                request.IsHodOverride && CanApproveOverride(),
                request.OverrideReason,
                sanitizedMarkings,
                cancellationToken).ConfigureAwait(false);

            await TryAuditAsync(
                request.IsHodOverride ? "OVERRIDE_ATTENDANCE" : "MARK_ATTENDANCE",
                "att.AttendanceSessions",
                sessionId,
                new { request.TimetableEntryId, Date = request.AttendanceDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), Count = sanitizedMarkings.Count, request.OverrideReason },
                cancellationToken).ConfigureAwait(false);

            var alertsDispatched = await DispatchShortageAlertsAsync(
                entry.AcademicYearId,
                entry.SectionId,
                entry.CourseId,
                cancellationToken).ConfigureAwait(false);

            return new CapturePeriodAttendanceResultDto
            {
                SessionId = sessionId,
                MarkedCount = sanitizedMarkings.Count,
                AlertsDispatchedCount = alertsDispatched
            };
        }

        public Task<IReadOnlyList<StudentSubjectAttendanceDto>> ListStudentPercentagesAsync(
            long? academicYearId = null,
            long? sectionId = null,
            long? courseId = null,
            long? studentId = null,
            decimal? belowPercent = null,
            CancellationToken cancellationToken = default)
        {
            studentId = EnforceStudentOrWardScope(studentId);
            return _repository.ListStudentPercentagesAsync(academicYearId, sectionId, courseId, studentId, belowPercent, cancellationToken);
        }

        public Task<IReadOnlyList<DailyAbsenteeItemDto>> ListDailyAbsenteesAsync(
            DateTime attendanceDate,
            long? academicYearId = null,
            long? sectionId = null,
            long? courseId = null,
            CancellationToken cancellationToken = default)
        {
            EnsureStaffReader();
            return _repository.ListDailyAbsenteesAsync(attendanceDate, academicYearId, sectionId, courseId, cancellationToken);
        }

        public Task<IReadOnlyList<MonthlyRegisterEntryDto>> ListMonthlyRegisterAsync(
            long academicYearId,
            int yearNumber,
            int monthNumber,
            long? sectionId = null,
            long? courseId = null,
            CancellationToken cancellationToken = default)
        {
            EnsureStaffReader();
            if (yearNumber < 2000 || yearNumber > 2100 || monthNumber < 1 || monthNumber > 12)
            {
                throw new ArgumentException("Valid YearNumber and MonthNumber (1-12) are required.");
            }

            return _repository.ListMonthlyRegisterAsync(academicYearId, yearNumber, monthNumber, sectionId, courseId, cancellationToken);
        }

        public async Task<byte[]> ExportMonthlyRegisterExcelAsync(
            long academicYearId,
            int yearNumber,
            int monthNumber,
            long? sectionId = null,
            long? courseId = null,
            CancellationToken cancellationToken = default)
        {
            var rows = await ListMonthlyRegisterAsync(academicYearId, yearNumber, monthNumber, sectionId, courseId, cancellationToken)
                .ConfigureAwait(false);

            return _excelExporter.Export(new ExcelExportRequest
            {
                SheetName = $"Attendance_{yearNumber}_{monthNumber:00}",
                Title = $"Monthly Attendance Register - {yearNumber}-{monthNumber:00}",
                Headers = new[] { "EnrolmentNo", "StudentName", "Section", "CourseCode", "CourseTitle", "Total", "Present", "Absent", "Leave", "OD", "Percent" },
                Rows = rows.Select(r => (IReadOnlyList<object?>)new object?[]
                {
                    r.EnrolmentNo, r.StudentName, r.SectionCode, r.CourseCode, r.CourseTitle,
                    r.TotalClasses, r.PresentCount, r.AbsentCount, r.LeaveCount, r.OdCount, r.AttendancePercent
                }).ToList()
            });
        }

        public Task<IReadOnlyList<ExamAttendanceEligibilityDto>> GetExamEligibilitySummaryAsync(
            long academicYearId,
            int? semesterNumber = null,
            long? sectionId = null,
            long? studentId = null,
            CancellationToken cancellationToken = default)
        {
            studentId = EnforceStudentOrWardScope(studentId);
            return _repository.GetExamEligibilitySummaryAsync(academicYearId, semesterNumber, sectionId, studentId, cancellationToken);
        }

        public Task<IReadOnlyList<CondonationRequestDto>> ListCondonationsAsync(
            long? academicYearId = null,
            string? status = null,
            long? studentId = null,
            CancellationToken cancellationToken = default)
        {
            studentId = EnforceStudentOrWardScope(studentId);
            return _repository.ListCondonationsAsync(academicYearId, status, studentId, cancellationToken);
        }

        public async Task<long> CreateCondonationAsync(CreateCondonationRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (_currentUser != null && _currentUser.IsInRole(SecurityConstants.STUDENT)
                && (!_currentUser.StudentId.HasValue || _currentUser.StudentId.Value != request.StudentId))
            {
                throw new UnauthorizedAccessException("Students may only submit condonation requests for themselves.");
            }

            if (request.CurrentPercent < 0 || request.CurrentPercent > 100)
            {
                throw new ArgumentException("CurrentPercent must be between 0 and 100.", nameof(request));
            }

            var id = await _repository.CreateCondonationAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync("CREATE", "att.CondonationRequests", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public async Task<int> ReviewCondonationAsync(
            long condonationRequestId,
            ReviewCondonationRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (!CanApproveOverride())
            {
                throw new UnauthorizedAccessException("Only HOD, Principal, Registrar, or Super Admin may review condonations.");
            }

            if (condonationRequestId <= 0)
            {
                throw new ArgumentException("Valid CondonationRequestId is required.", nameof(condonationRequestId));
            }

            var status = request.Status.Trim();
            if (!string.Equals(status, "Approved", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(status, "Rejected", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Review status must be Approved or Rejected.", nameof(request));
            }

            var normalizedStatus = char.ToUpperInvariant(status[0]) + status[1..].ToLowerInvariant();
            var reviewerId = _currentUser?.UserId ?? 0;
            var updated = await _repository
                .ReviewCondonationAsync(condonationRequestId, normalizedStatus, reviewerId, request.ReviewerRemarks, cancellationToken)
                .ConfigureAwait(false);

            if (updated == 0)
            {
                throw new InvalidOperationException("Condonation request was not found or has already been reviewed.");
            }

            await TryAuditAsync("REVIEW", "att.CondonationRequests", condonationRequestId, request, cancellationToken).ConfigureAwait(false);
            return updated;
        }

        public async Task<BiometricImportResultDto> ImportBiometricPunchesAsync(
            BiometricBatchImportRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureAdminStaff();

            if (request.Punches == null || request.Punches.Count == 0)
            {
                throw new ArgumentException("At least one biometric punch record is required.", nameof(request));
            }

            var debounceSeconds = _options.BiometricDebounceSeconds > 0 ? _options.BiometricDebounceSeconds : 60;
            var sourceFormat = string.IsNullOrWhiteSpace(request.SourceFormat) ? "CSV" : request.SourceFormat.Trim().ToUpperInvariant();
            var result = new BiometricImportResultDto();

            foreach (var punch in request.Punches.OrderBy(p => p.PunchTimeUtc))
            {
                if (string.IsNullOrWhiteSpace(punch.EmployeeCode))
                {
                    throw new ArgumentException("EmployeeCode is required on every biometric punch.", nameof(request));
                }

                var direction = string.IsNullOrWhiteSpace(punch.Direction) ? "IN" : punch.Direction.Trim().ToUpperInvariant();
                if (!AttendanceConstants.BiometricDirections.Contains(direction, StringComparer.Ordinal))
                {
                    throw new ArgumentException($"Invalid biometric direction '{punch.Direction}'.", nameof(request));
                }

                result.TotalReceived++;
                var inserted = await _repository.InsertBiometricPunchWithDebounceAsync(
                    new BiometricPunchInput
                    {
                        EmployeeCode = punch.EmployeeCode.Trim().ToUpperInvariant(),
                        DeviceId = string.IsNullOrWhiteSpace(punch.DeviceId) ? "BIO-GATE-01" : punch.DeviceId.Trim(),
                        PunchTimeUtc = punch.PunchTimeUtc,
                        Direction = direction
                    },
                    sourceFormat,
                    debounceSeconds,
                    cancellationToken).ConfigureAwait(false);

                if (inserted)
                {
                    result.InsertedCount++;
                }
                else
                {
                    result.DebouncedCount++;
                }
            }

            return result;
        }

        public async Task<BiometricImportResultDto> ImportBiometricCsvAsync(
            Stream csvStream,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(csvStream);
            EnsureAdminStaff();

            using var reader = new StreamReader(csvStream);
            var punches = new List<BiometricPunchInput>();
            var lineNo = 0;

            while (await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false) is { } line)
            {
                lineNo++;
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                var parts = line.Split(',');
                if (lineNo == 1 && parts[0].Trim().Equals("EmployeeCode", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (parts.Length < 3)
                {
                    throw new ArgumentException($"Invalid biometric CSV line {lineNo}: expected EmployeeCode,DeviceId,PunchTimeUtc[,Direction].");
                }

                if (!DateTime.TryParse(parts[2].Trim(), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var punchUtc))
                {
                    throw new ArgumentException($"Invalid timestamp '{parts[2]}' on CSV line {lineNo}.");
                }

                punches.Add(new BiometricPunchInput
                {
                    EmployeeCode = parts[0].Trim(),
                    DeviceId = parts[1].Trim(),
                    PunchTimeUtc = punchUtc,
                    Direction = parts.Length >= 4 && !string.IsNullOrWhiteSpace(parts[3]) ? parts[3].Trim() : "IN"
                });
            }

            return await ImportBiometricPunchesAsync(new BiometricBatchImportRequest
            {
                SourceFormat = "CSV",
                Punches = punches
            }, cancellationToken).ConfigureAwait(false);
        }

        public Task<IReadOnlyList<BiometricPunchLogDto>> ListBiometricPunchesAsync(
            string? employeeCode = null,
            int maxRows = 100,
            CancellationToken cancellationToken = default)
        {
            EnsureStaffReader();
            return _repository.ListBiometricPunchesAsync(employeeCode, maxRows, cancellationToken);
        }

        private async Task<int> DispatchShortageAlertsAsync(
            long academicYearId,
            long sectionId,
            long courseId,
            CancellationToken cancellationToken)
        {
            var threshold = _options.ShortageThresholdPercent > 0 ? _options.ShortageThresholdPercent : 75.00m;
            var cooldownHours = _options.AlertCooldownHours > 0 ? _options.AlertCooldownHours : 168;

            var belowList = await _repository
                .ListStudentPercentagesAsync(academicYearId, sectionId, courseId, null, threshold, cancellationToken)
                .ConfigureAwait(false);

            var dispatched = 0;
            foreach (var item in belowList)
            {
                var recipient = !string.IsNullOrWhiteSpace(item.ParentMobile)
                    ? item.ParentMobile
                    : item.StudentEmail;

                if (string.IsNullOrWhiteSpace(recipient))
                {
                    continue;
                }

                var channel = !string.IsNullOrWhiteSpace(item.ParentMobile) ? "SMS" : "EMAIL";
                long? outboxJobId = null;

                var shouldDispatch = await _repository.TryRecordAlertWithCooldownAsync(
                    academicYearId,
                    item.StudentId,
                    courseId,
                    item.AttendancePercent,
                    threshold,
                    channel,
                    recipient,
                    cooldownHours,
                    outboxJobId,
                    cancellationToken).ConfigureAwait(false);

                if (!shouldDispatch)
                {
                    continue;
                }

                if (_notificationDispatcher != null)
                {
                    var messageBody = $"Alert: Attendance for {item.StudentName} in {item.CourseCode} is {item.AttendancePercent:0.##}% (below {threshold:0.##}%). Please ensure regular attendance.";
                    var payload = JsonSerializer.Serialize(new
                    {
                        Body = messageBody,
                        TemplateCode = "ATT_LOW_ATTENDANCE_ALERT",
                        DltTemplateId = "DLT-TMPL-ATT-75"
                    });

                    if (!string.IsNullOrWhiteSpace(item.ParentMobile))
                    {
                        await _notificationDispatcher.EnqueueAsync(
                            new NotificationDispatchRequest
                            {
                                JobType = "ATT_LOW_ATTENDANCE_ALERT",
                                Channel = "SMS",
                                Recipient = item.ParentMobile,
                                Subject = $"Low Attendance Alert - {item.CourseCode}",
                                PayloadJson = payload,
                                CorrelationId = _currentUser?.CorrelationId
                            },
                            cancellationToken).ConfigureAwait(false);
                    }

                    if (!string.IsNullOrWhiteSpace(item.StudentEmail))
                    {
                        await _notificationDispatcher.EnqueueAsync(
                            new NotificationDispatchRequest
                            {
                                JobType = "ATT_LOW_ATTENDANCE_ALERT",
                                Channel = "EMAIL",
                                Recipient = item.StudentEmail,
                                Subject = $"Low Attendance Alert - {item.CourseCode}",
                                PayloadJson = payload,
                                CorrelationId = _currentUser?.CorrelationId
                            },
                            cancellationToken).ConfigureAwait(false);
                    }
                }

                dispatched++;
            }

            return dispatched;
        }

        private long? EnforceStudentOrWardScope(long? requestedStudentId)
        {
            if (_currentUser == null || !_currentUser.IsAuthenticated)
            {
                return requestedStudentId;
            }

            if (_currentUser.IsInRole(SecurityConstants.STUDENT))
            {
                if (!_currentUser.StudentId.HasValue)
                {
                    throw new UnauthorizedAccessException("Student context missing.");
                }

                if (requestedStudentId.HasValue && requestedStudentId.Value != _currentUser.StudentId.Value)
                {
                    throw new UnauthorizedAccessException("Students may only view their own attendance.");
                }

                return _currentUser.StudentId.Value;
            }

            if (_currentUser.IsInRole(SecurityConstants.PARENT)
                && !_currentUser.HasAnyRole(SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR, SecurityConstants.HOD, SecurityConstants.FACULTY))
            {
                if (_currentUser.WardStudentIds.Count == 0)
                {
                    throw new UnauthorizedAccessException("No ward mapping found for parent account.");
                }

                if (requestedStudentId.HasValue && !_currentUser.WardStudentIds.Contains(requestedStudentId.Value))
                {
                    throw new UnauthorizedAccessException("Parents may only view attendance for linked wards.");
                }

                return requestedStudentId ?? _currentUser.WardStudentIds[0];
            }

            if (!_currentUser.HasAnyRole(
                SecurityConstants.SUPER_ADMIN,
                SecurityConstants.PRINCIPAL,
                SecurityConstants.REGISTRAR,
                SecurityConstants.HOD,
                SecurityConstants.FACULTY,
                SecurityConstants.EXAM_CONTROLLER))
            {
                throw new UnauthorizedAccessException("Insufficient permissions to view student attendance.");
            }

            return requestedStudentId;
        }

        private void EnsureStaffReader()
        {
            if (_currentUser == null)
            {
                return;
            }
            if (!_currentUser.IsAuthenticated)
            {
                throw new UnauthorizedAccessException("Authentication is required.");
            }

            if (!_currentUser.HasAnyRole(
                SecurityConstants.SUPER_ADMIN,
                SecurityConstants.PRINCIPAL,
                SecurityConstants.REGISTRAR,
                SecurityConstants.HOD,
                SecurityConstants.FACULTY,
                SecurityConstants.EXAM_CONTROLLER))
            {
                throw new UnauthorizedAccessException("Staff role is required for this attendance operation.");
            }
        }

        private void EnsureAttendanceMarker()
        {
            if (_currentUser == null)
            {
                return;
            }
            if (!_currentUser.IsAuthenticated)
            {
                throw new UnauthorizedAccessException("Authentication is required.");
            }

            if (!_currentUser.HasAnyRole(
                SecurityConstants.SUPER_ADMIN,
                SecurityConstants.PRINCIPAL,
                SecurityConstants.REGISTRAR,
                SecurityConstants.HOD,
                SecurityConstants.FACULTY))
            {
                throw new UnauthorizedAccessException("Faculty, HOD, or Admin role is required to capture attendance.");
            }
        }

        private void EnsureAdminStaff()
        {
            if (_currentUser == null)
            {
                return;
            }
            if (!_currentUser.IsAuthenticated)
            {
                throw new UnauthorizedAccessException("Authentication is required.");
            }

            if (!_currentUser.HasAnyRole(SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR, SecurityConstants.HOD))
            {
                throw new UnauthorizedAccessException("Admin or HOD role is required for biometric attendance import.");
            }
        }

        private bool CanApproveOverride()
        {
            return _currentUser == null
                || !_currentUser.IsAuthenticated
                || _currentUser.HasAnyRole(SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR, SecurityConstants.HOD);
        }

        private bool IsFacultyOnly()
        {
            return _currentUser != null
                && _currentUser.IsInRole(SecurityConstants.FACULTY)
                && !_currentUser.HasAnyRole(SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR, SecurityConstants.HOD);
        }

        private bool IsHodOnly()
        {
            return _currentUser != null
                && _currentUser.IsInRole(SecurityConstants.HOD)
                && !_currentUser.HasAnyRole(SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR);
        }

        private async Task TryAuditAsync(string action, string entityName, long entityId, object payload, CancellationToken cancellationToken)
        {
            if (_auditService == null)
            {
                return;
            }

            await _auditService.WriteAsync(
                new AuditLogWriteRequest
                {
                    UserId = _currentUser?.UserId,
                    Action = action,
                    EntityName = entityName,
                    EntityId = entityId.ToString(CultureInfo.InvariantCulture),
                    NewValuesJson = JsonSerializer.Serialize(payload),
                    IpAddress = _currentUser?.IpAddress,
                    CorrelationId = _currentUser?.CorrelationId
                },
                cancellationToken).ConfigureAwait(false);
        }
    }
}
