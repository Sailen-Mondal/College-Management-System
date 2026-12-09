// Author: Anushka
// Date: 2026-12-03
// Purpose: Student and Parent Portal business service aggregating timetable, attendance, results, fees, notices, and profile requests.

using System.Globalization;
using System.Text.Json;
using CMS.Business.Attendance;
using CMS.Business.Common;
using CMS.Business.Exams;
using CMS.DataAccess.Communication;
using CMS.DataAccess.Exams;
using CMS.DataAccess.Fees;
using CMS.DataAccess.Library;
using CMS.DataAccess.Portal;
using CMS.DataAccess.Students;
using CMS.DataAccess.Timetable;
using CMS.Models.Common;
using CMS.Models.Portal;

namespace CMS.Business.Portal
{
    public interface IPortalService
    {
        Task<StudentPortalDashboardDto> GetDashboardAsync(long? studentId = null, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ProfileUpdateRequestDto>> ListProfileRequestsAsync(long? studentId = null, string? status = null, CancellationToken cancellationToken = default);
        Task<long> SubmitProfileRequestAsync(SubmitProfileUpdateRequest request, CancellationToken cancellationToken = default);
        Task<int> ReviewProfileRequestAsync(long requestId, ReviewProfileUpdateRequest request, CancellationToken cancellationToken = default);
    }

    public sealed class PortalService : IPortalService
    {
        private readonly IPortalRepository _portalRepository;
        private readonly IStudentRepository _studentRepository;
        private readonly ITimetableRepository _timetableRepository;
        private readonly IAttendanceEligibilityReader _attendanceReader;
        private readonly IExamRepository _examRepository;
        private readonly IFeeRepository _feeRepository;
        private readonly ILibraryRepository _libraryRepository;
        private readonly INoticeRepository _noticeRepository;
        private readonly ICurrentUserContext? _currentUser;
        private readonly IAuditService? _auditService;
        private readonly IExamService? _examService;

        public PortalService(
            IPortalRepository portalRepository,
            IStudentRepository studentRepository,
            ITimetableRepository timetableRepository,
            IAttendanceEligibilityReader attendanceReader,
            IExamRepository examRepository,
            IFeeRepository feeRepository,
            ILibraryRepository libraryRepository,
            INoticeRepository noticeRepository,
            ICurrentUserContext? currentUser = null,
            IAuditService? auditService = null,
            IExamService? examService = null)
        {
            ArgumentNullException.ThrowIfNull(portalRepository);
            ArgumentNullException.ThrowIfNull(studentRepository);
            ArgumentNullException.ThrowIfNull(timetableRepository);
            ArgumentNullException.ThrowIfNull(attendanceReader);
            ArgumentNullException.ThrowIfNull(examRepository);
            ArgumentNullException.ThrowIfNull(feeRepository);
            ArgumentNullException.ThrowIfNull(libraryRepository);
            ArgumentNullException.ThrowIfNull(noticeRepository);

            _portalRepository = portalRepository;
            _studentRepository = studentRepository;
            _timetableRepository = timetableRepository;
            _attendanceReader = attendanceReader;
            _examRepository = examRepository;
            _feeRepository = feeRepository;
            _libraryRepository = libraryRepository;
            _noticeRepository = noticeRepository;
            _currentUser = currentUser;
            _auditService = auditService;
            _examService = examService;
        }

        public async Task<StudentPortalDashboardDto> GetDashboardAsync(long? studentId = null, CancellationToken cancellationToken = default)
        {
            var resolvedId = await ResolvePortalStudentIdAsync(studentId, cancellationToken).ConfigureAwait(false);
            var student = await _studentRepository.GetStudentByIdAsync(resolvedId, null, cancellationToken).ConfigureAwait(false)
                ?? throw new KeyNotFoundException($"Student {resolvedId} was not found.");

            var wards = _currentUser != null && _currentUser.IsInRole(SecurityConstants.PARENT) && _currentUser.UserId.HasValue
                ? (await _studentRepository.ListParentWardsAsync(_currentUser.UserId.Value, null, cancellationToken).ConfigureAwait(false))?.ToList() ?? new()
                : new List<CMS.Models.Students.ParentWardDto>();

            var todayDow = (int)DateTime.UtcNow.DayOfWeek;
            if (todayDow == 0) todayDow = 1; // Show Monday slots if Sunday.

            var timetable = student.SectionId.HasValue
                ? (await _timetableRepository.ListEntriesAsync(student.AcademicYearId, student.CurrentSemester, student.SectionId.Value, dayOfWeek: todayDow, activeOnly: true, cancellationToken: cancellationToken).ConfigureAwait(false))?.ToList() ?? new()
                : new List<CMS.Models.Timetable.TimetableEntryDto>();

            var attendance = (await _attendanceReader.GetExamEligibilitySummaryAsync(student.AcademicYearId, student.CurrentSemester, null, resolvedId, cancellationToken).ConfigureAwait(false))?.ToList() ?? new();
            var results = (await _examRepository.ListSemesterResultsAsync(null, resolvedId, publishedOnly: true, cancellationToken: cancellationToken).ConfigureAwait(false))?.ToList() ?? new();
            var demands = (await _feeRepository.ListDemandsAsync(student.AcademicYearId, resolvedId, null, false, cancellationToken).ConfigureAwait(false))?.ToList() ?? new();
            var payments = (await _feeRepository.ListPaymentsAsync(resolvedId, null, null, null, cancellationToken).ConfigureAwait(false))?.ToList() ?? new();
            var hallTickets = _examService != null
                ? (await _examService.ListHallTicketsAsync(null, resolvedId, cancellationToken).ConfigureAwait(false))?.ToList() ?? new()
                : (await _examRepository.ListHallTicketsAsync(null, resolvedId, cancellationToken).ConfigureAwait(false))?.ToList() ?? new();
            var loans = (await _libraryRepository.ListLoansAsync(studentId: resolvedId, loanStatus: "Active", cancellationToken: cancellationToken).ConfigureAwait(false))?.ToList() ?? new();
            var notices = (await _noticeRepository.ListNoticesAsync(status: "Published", cancellationToken: cancellationToken).ConfigureAwait(false))?.Take(10).ToList() ?? new();
            var requests = (await _portalRepository.ListProfileRequestsAsync(resolvedId, null, cancellationToken).ConfigureAwait(false))?.ToList() ?? new();

            return new StudentPortalDashboardDto
            {
                Student = student,
                LinkedWards = wards,
                TodayTimetable = timetable,
                AttendanceSummary = attendance,
                PublishedResults = results,
                FeeDemands = demands,
                FeePayments = payments,
                HallTickets = hallTickets,
                ActiveLibraryLoans = loans,
                RecentNotices = notices,
                ProfileUpdateRequests = requests
            };
        }

        public async Task<IReadOnlyList<ProfileUpdateRequestDto>> ListProfileRequestsAsync(long? studentId = null, string? status = null, CancellationToken cancellationToken = default)
        {
            if (IsStudentOrParentOnly())
            {
                studentId = await ResolvePortalStudentIdAsync(studentId, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                EnsureAdminReviewer();
            }
            return await _portalRepository.ListProfileRequestsAsync(studentId, status, cancellationToken).ConfigureAwait(false);
        }

        public async Task<long> SubmitProfileRequestAsync(SubmitProfileUpdateRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            var resolvedStudentId = await ResolvePortalStudentIdAsync(request.StudentId, cancellationToken).ConfigureAwait(false);
            var id = await _portalRepository.CreateProfileRequestAsync(resolvedStudentId, _currentUser?.UserId ?? 0, request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync("SUBMIT_PROFILE_UPDATE", "sis.ProfileUpdateRequests", id, new { resolvedStudentId, request.Reason }, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public async Task<int> ReviewProfileRequestAsync(long requestId, ReviewProfileUpdateRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureAdminReviewer();
            var status = request.Status.Trim();
            if (!status.Equals("Approved", StringComparison.OrdinalIgnoreCase) && !status.Equals("Rejected", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Status must be Approved or Rejected.", nameof(request));
            }
            var normalized = char.ToUpperInvariant(status[0]) + status[1..].ToLowerInvariant();
            var rows = await _portalRepository.ReviewProfileRequestAsync(requestId, normalized, _currentUser?.UserId ?? 0, request.ReviewerRemarks, cancellationToken).ConfigureAwait(false);
            if (rows == 0)
            {
                throw new InvalidOperationException("Profile update request not found or already reviewed.");
            }
            await TryAuditAsync("REVIEW_PROFILE_UPDATE", "sis.ProfileUpdateRequests", requestId, request, cancellationToken).ConfigureAwait(false);
            return rows;
        }

        private bool IsStudentOrParentOnly()
        {
            return _currentUser != null
                && _currentUser.IsAuthenticated
                && _currentUser.HasAnyRole(SecurityConstants.STUDENT, SecurityConstants.PARENT)
                && !_currentUser.HasAnyRole(SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR);
        }

        private void EnsureAdminReviewer()
        {
            if (_currentUser == null)
            {
                return;
            }
            if (!_currentUser.IsAuthenticated)
            {
                throw new UnauthorizedAccessException("Authentication is required to review profile update requests.");
            }
            if (!_currentUser.HasAnyRole(SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR))
            {
                throw new UnauthorizedAccessException("Registrar or Admin approval is required for profile update requests.");
            }
        }

        private async Task<long> ResolvePortalStudentIdAsync(long? requestedStudentId, CancellationToken cancellationToken)
        {
            if (_currentUser == null || !_currentUser.IsAuthenticated)
            {
                throw new UnauthorizedAccessException("Authentication is required to access the student portal.");
            }

            if (_currentUser.HasAnyRole(SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR, SecurityConstants.HOD))
            {
                if (!requestedStudentId.HasValue || requestedStudentId.Value <= 0)
                {
                    var activeStudents = await _studentRepository.ListStudentsAsync(status: "Active", cancellationToken: cancellationToken).ConfigureAwait(false);
                    var firstStudent = activeStudents.FirstOrDefault()
                        ?? (await _studentRepository.ListStudentsAsync(cancellationToken: cancellationToken).ConfigureAwait(false)).FirstOrDefault();
                    if (firstStudent == null)
                    {
                        throw new KeyNotFoundException("No student records are available to preview in the portal.");
                    }

                    return firstStudent.StudentId;
                }
                return requestedStudentId.Value;
            }

            if (_currentUser.IsInRole(SecurityConstants.STUDENT))
            {
                if (!_currentUser.StudentId.HasValue)
                {
                    throw new UnauthorizedAccessException("Student context missing.");
                }
                if (requestedStudentId.HasValue && requestedStudentId.Value != _currentUser.StudentId.Value)
                {
                    throw new UnauthorizedAccessException("Students may only access their own portal.");
                }
                return _currentUser.StudentId.Value;
            }

            if (_currentUser.IsInRole(SecurityConstants.PARENT))
            {
                var wardIds = new HashSet<long>(_currentUser.WardStudentIds);
                if (_currentUser.UserId.HasValue)
                {
                    var dbWards = await _studentRepository.ListParentWardsAsync(_currentUser.UserId.Value, null, cancellationToken).ConfigureAwait(false);
                    foreach (var w in dbWards) wardIds.Add(w.StudentId);
                }

                if (wardIds.Count == 0)
                {
                    throw new UnauthorizedAccessException("Parent has no linked student wards.");
                }
                if (requestedStudentId.HasValue && !wardIds.Contains(requestedStudentId.Value))
                {
                    throw new UnauthorizedAccessException("Parents may only access linked ward portals.");
                }
                return requestedStudentId ?? wardIds.First();
            }

            throw new UnauthorizedAccessException("Portal access denied.");
        }

        private async Task TryAuditAsync(string action, string entityName, long entityId, object payload, CancellationToken cancellationToken)
        {
            if (_auditService == null) return;
            await _auditService.WriteAsync(new AuditLogWriteRequest
            {
                UserId = _currentUser?.UserId,
                Action = action,
                EntityName = entityName,
                EntityId = entityId.ToString(CultureInfo.InvariantCulture),
                NewValuesJson = JsonSerializer.Serialize(payload),
                IpAddress = _currentUser?.IpAddress,
                CorrelationId = _currentUser?.CorrelationId
            }, cancellationToken).ConfigureAwait(false);
        }
    }
}
