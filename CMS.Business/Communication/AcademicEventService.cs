// Author: Anushka
// Date: 2026-12-03
// Purpose: Implements Academic Events Calendar CRUD, date/audience filtering, and status updates with audit logging (FR-COM-03).

using CMS.Business.Common;
using CMS.DataAccess.Communication;
using CMS.Models.Common;
using CMS.Models.Communication;

namespace CMS.Business.Communication
{
    public interface IAcademicEventService
    {
        Task<IReadOnlyList<AcademicEventDto>> ListEventsAsync(
            long? academicYearId = null,
            long? departmentId = null,
            string? eventType = null,
            string? status = null,
            DateTime? fromUtc = null,
            DateTime? toUtc = null,
            bool includeCancelled = false,
            int maxRows = 150,
            CancellationToken cancellationToken = default);

        Task<AcademicEventDto> GetEventByIdAsync(long academicEventId, CancellationToken cancellationToken = default);

        Task<long> UpsertEventAsync(UpsertAcademicEventRequest request, CancellationToken cancellationToken = default);

        Task<int> UpdateEventStatusAsync(long academicEventId, string newStatus, CancellationToken cancellationToken = default);
    }

    public sealed class AcademicEventService : IAcademicEventService
    {
        private readonly IAcademicEventRepository _repository;
        private readonly ICurrentUserContext? _currentUser;
        private readonly IAuditService? _auditService;

        public AcademicEventService(
            IAcademicEventRepository repository,
            ICurrentUserContext? currentUser = null,
            IAuditService? auditService = null)
        {
            ArgumentNullException.ThrowIfNull(repository);
            _repository = repository;
            _currentUser = currentUser;
            _auditService = auditService;
        }

        public async Task<IReadOnlyList<AcademicEventDto>> ListEventsAsync(
            long? academicYearId = null,
            long? departmentId = null,
            string? eventType = null,
            string? status = null,
            DateTime? fromUtc = null,
            DateTime? toUtc = null,
            bool includeCancelled = false,
            int maxRows = 150,
            CancellationToken cancellationToken = default)
        {
            if (fromUtc.HasValue && toUtc.HasValue && toUtc.Value < fromUtc.Value)
            {
                throw new ArgumentException("ToUtc cannot be earlier than FromUtc.", nameof(toUtc));
            }

            var normalizedType = CommunicationServiceHelpers.NormalizeOptionalAllowed(eventType, AcademicEventTypes.All, nameof(eventType));
            var normalizedStatus = CommunicationServiceHelpers.NormalizeOptionalAllowed(status, AcademicEventStatuses.All, nameof(status));

            if (!CommunicationServiceHelpers.IsAuthenticated(_currentUser) || CommunicationServiceHelpers.IsAdminStaff(_currentUser))
            {
                return await _repository.ListEventsAsync(
                    academicYearId,
                    departmentId,
                    normalizedType,
                    normalizedStatus,
                    fromUtc,
                    toUtc,
                    null,
                    matchAudience: false,
                    includeCancelled: includeCancelled,
                    maxRows: maxRows,
                    cancellationToken: cancellationToken).ConfigureAwait(false);
            }

            var viewerDeptId = departmentId;
            if (_currentUser!.DepartmentId.HasValue)
            {
                if (departmentId.HasValue && departmentId.Value != _currentUser.DepartmentId.Value)
                {
                    throw new UnauthorizedAccessException("You cannot filter calendar events exclusively for another department.");
                }

                viewerDeptId = _currentUser.DepartmentId.Value;
            }

            var rolesCsv = _currentUser.RoleCodes.Count > 0 ? string.Join(",", _currentUser.RoleCodes) : null;
            var canManage = CommunicationServiceHelpers.CanManageCommunication(_currentUser);

            return await _repository.ListEventsAsync(
                academicYearId,
                viewerDeptId,
                normalizedType,
                normalizedStatus,
                fromUtc,
                toUtc,
                canManage ? "*" : rolesCsv,
                matchAudience: !CommunicationServiceHelpers.IsAdminStaff(_currentUser),
                includeCancelled: canManage && includeCancelled,
                maxRows: maxRows,
                cancellationToken: cancellationToken).ConfigureAwait(false);
        }

        public async Task<AcademicEventDto> GetEventByIdAsync(long academicEventId, CancellationToken cancellationToken = default)
        {
            if (academicEventId <= 0)
            {
                throw new ArgumentException("Valid AcademicEventId is required.", nameof(academicEventId));
            }

            var ev = await _repository.GetEventByIdAsync(academicEventId, cancellationToken).ConfigureAwait(false);
            if (ev == null)
            {
                throw new KeyNotFoundException($"Academic event {academicEventId} was not found.");
            }

            EnsureCanViewEvent(ev);
            return ev;
        }

        public async Task<long> UpsertEventAsync(UpsertAcademicEventRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var title = CommunicationServiceHelpers.RequireText(request.Title, nameof(request.Title), 200);
            var eventType = CommunicationServiceHelpers.NormalizeAllowed(request.EventType, AcademicEventTypes.All, nameof(request.EventType));
            var status = CommunicationServiceHelpers.NormalizeAllowed(request.Status, AcademicEventStatuses.All, nameof(request.Status));

            if (request.EndDateTimeUtc < request.StartDateTimeUtc)
            {
                throw new ArgumentException("Event end date/time cannot be earlier than start date/time.", nameof(request));
            }

            var audienceRole = string.IsNullOrWhiteSpace(request.AudienceRoleCode)
                ? null
                : request.AudienceRoleCode.Trim().ToUpperInvariant();
            if (audienceRole != null && audienceRole != "ALL" && !SecurityConstants.Roles.All.Contains(audienceRole, StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException($"Unsupported AudienceRoleCode '{request.AudienceRoleCode}'.", nameof(request));
            }

            if (CommunicationServiceHelpers.IsAuthenticated(_currentUser))
            {
                if (!CommunicationServiceHelpers.CanManageCommunication(_currentUser))
                {
                    throw new UnauthorizedAccessException("You are not authorized to create or modify academic events.");
                }

                if (request.AcademicEventId.HasValue && request.AcademicEventId.Value > 0)
                {
                    var existing = await _repository.GetEventByIdAsync(request.AcademicEventId.Value, cancellationToken).ConfigureAwait(false);
                    if (existing == null)
                    {
                        throw new KeyNotFoundException($"Academic event {request.AcademicEventId.Value} was not found.");
                    }

                    EnsureHodEventAccess(existing.DepartmentId);
                }

                EnsureHodEventAccess(request.DepartmentId);
            }

            var sanitized = new UpsertAcademicEventRequest
            {
                AcademicEventId = request.AcademicEventId,
                AcademicYearId = request.AcademicYearId is > 0 ? request.AcademicYearId : null,
                DepartmentId = request.DepartmentId is > 0 ? request.DepartmentId : null,
                Title = title,
                EventType = eventType,
                Description = CommunicationServiceHelpers.SafeTruncate(request.Description, 2000),
                Venue = CommunicationServiceHelpers.SafeTruncate(request.Venue, 150),
                StartDateTimeUtc = request.StartDateTimeUtc,
                EndDateTimeUtc = request.EndDateTimeUtc,
                IsAllDay = request.IsAllDay,
                AudienceRoleCode = audienceRole,
                Status = status
            };

            var eventId = await _repository.UpsertEventAsync(
                sanitized,
                _currentUser?.UserId,
                _currentUser?.Username,
                cancellationToken).ConfigureAwait(false);

            await CommunicationServiceHelpers.TryAuditAsync(
                _auditService,
                _currentUser,
                request.AcademicEventId.HasValue ? "UPDATE_ACADEMIC_EVENT" : "CREATE_ACADEMIC_EVENT",
                "comm.AcademicEvents",
                eventId,
                null,
                new { Title = title, EventType = eventType, Status = status, StartDateTimeUtc = sanitized.StartDateTimeUtc },
                cancellationToken).ConfigureAwait(false);

            return eventId;
        }

        public async Task<int> UpdateEventStatusAsync(long academicEventId, string newStatus, CancellationToken cancellationToken = default)
        {
            if (academicEventId <= 0)
            {
                throw new ArgumentException("Valid AcademicEventId is required.", nameof(academicEventId));
            }

            var normalizedStatus = CommunicationServiceHelpers.NormalizeAllowed(newStatus, AcademicEventStatuses.All, nameof(newStatus));
            var existing = await _repository.GetEventByIdAsync(academicEventId, cancellationToken).ConfigureAwait(false);
            if (existing == null)
            {
                throw new KeyNotFoundException($"Academic event {academicEventId} was not found.");
            }

            if (CommunicationServiceHelpers.IsAuthenticated(_currentUser))
            {
                if (!CommunicationServiceHelpers.CanManageCommunication(_currentUser))
                {
                    throw new UnauthorizedAccessException("You are not authorized to update event status.");
                }

                EnsureHodEventAccess(existing.DepartmentId);
            }

            var updated = await _repository.UpdateEventStatusAsync(academicEventId, normalizedStatus, cancellationToken).ConfigureAwait(false);

            await CommunicationServiceHelpers.TryAuditAsync(
                _auditService,
                _currentUser,
                "UPDATE_ACADEMIC_EVENT_STATUS",
                "comm.AcademicEvents",
                academicEventId,
                new { existing.Status },
                new { Status = normalizedStatus },
                cancellationToken).ConfigureAwait(false);

            return updated;
        }

        private void EnsureCanViewEvent(AcademicEventDto ev)
        {
            if (!CommunicationServiceHelpers.IsAuthenticated(_currentUser) || CommunicationServiceHelpers.IsAdminStaff(_currentUser))
            {
                return;
            }

            if (CommunicationServiceHelpers.CanManageCommunication(_currentUser))
            {
                if (_currentUser!.DepartmentId.HasValue && ev.DepartmentId.HasValue && ev.DepartmentId.Value != _currentUser.DepartmentId.Value)
                {
                    throw new UnauthorizedAccessException("Event belongs to another department.");
                }
                return;
            }

            if (string.Equals(ev.Status, AcademicEventStatuses.Cancelled, StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException("Cancelled events are hidden from general view.");
            }

            if (ev.DepartmentId.HasValue && _currentUser!.DepartmentId.HasValue && ev.DepartmentId.Value != _currentUser.DepartmentId.Value)
            {
                throw new UnauthorizedAccessException("You cannot view events scoped to another department.");
            }

            if (!string.IsNullOrWhiteSpace(ev.AudienceRoleCode)
                && !string.Equals(ev.AudienceRoleCode, "ALL", StringComparison.OrdinalIgnoreCase)
                && !_currentUser!.RoleCodes.Any(r => string.Equals(r, ev.AudienceRoleCode, StringComparison.OrdinalIgnoreCase)))
            {
                throw new UnauthorizedAccessException("You are not in the target audience for this event.");
            }
        }

        private void EnsureHodEventAccess(long? eventDepartmentId)
        {
            if (CommunicationServiceHelpers.IsAdminStaff(_currentUser) || !_currentUser!.IsInRole(SecurityConstants.HOD))
            {
                return;
            }

            if (!_currentUser.DepartmentId.HasValue)
            {
                throw new UnauthorizedAccessException("HOD department assignment is required to manage academic events.");
            }

            if (!eventDepartmentId.HasValue || eventDepartmentId.Value != _currentUser.DepartmentId.Value)
            {
                throw new UnauthorizedAccessException("HOD can create or modify academic events only for their assigned department.");
            }
        }
    }
}
