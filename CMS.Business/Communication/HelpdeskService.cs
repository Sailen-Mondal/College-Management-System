// Author: Anushka
// Date: 2026-12-03
// Purpose: Implements Helpdesk/Grievance ticket lifecycle, IDOR ownership checks via ICurrentUserContext, comment threads, and audit logging (FR-COM-04).

using CMS.Business.Common;
using CMS.DataAccess.Communication;
using CMS.Models.Common;
using CMS.Models.Communication;

namespace CMS.Business.Communication
{
    public interface IHelpdeskService
    {
        Task<long> CreateTicketAsync(CreateHelpdeskTicketRequest request, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<HelpdeskTicketDto>> ListTicketsAsync(
            string? status = null,
            string? category = null,
            string? priority = null,
            long? departmentId = null,
            long? raisedByUserId = null,
            long? assignedToUserId = null,
            string? searchTerm = null,
            int maxRows = 100,
            CancellationToken cancellationToken = default);

        Task<HelpdeskTicketDetailDto> GetTicketDetailAsync(long ticketId, CancellationToken cancellationToken = default);

        Task<long> AddCommentAsync(long ticketId, AddHelpdeskCommentRequest request, CancellationToken cancellationToken = default);

        Task<int> UpdateTicketStatusAsync(long ticketId, UpdateHelpdeskTicketStatusRequest request, CancellationToken cancellationToken = default);
    }

    public sealed class HelpdeskService : IHelpdeskService
    {
        private readonly IHelpdeskRepository _repository;
        private readonly IInAppNotificationRepository? _inAppRepository;
        private readonly ICurrentUserContext? _currentUser;
        private readonly IAuditService? _auditService;

        public HelpdeskService(
            IHelpdeskRepository repository,
            IInAppNotificationRepository? inAppRepository = null,
            ICurrentUserContext? currentUser = null,
            IAuditService? auditService = null)
        {
            ArgumentNullException.ThrowIfNull(repository);
            _repository = repository;
            _inAppRepository = inAppRepository;
            _currentUser = currentUser;
            _auditService = auditService;
        }

        public async Task<long> CreateTicketAsync(CreateHelpdeskTicketRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var userId = CommunicationServiceHelpers.RequireUserId(_currentUser, "Authenticated user identity is required to raise a helpdesk ticket.");
            var subject = CommunicationServiceHelpers.RequireText(request.Subject, nameof(request.Subject), 200);
            var description = CommunicationServiceHelpers.RequireText(request.Description, nameof(request.Description), 8000);
            var category = CommunicationServiceHelpers.NormalizeAllowed(request.Category, HelpdeskCategories.All, nameof(request.Category));
            var priority = CommunicationServiceHelpers.NormalizeAllowed(request.Priority, HelpdeskPriorities.All, nameof(request.Priority));

            var actorName = string.IsNullOrWhiteSpace(_currentUser!.Username) ? $"user-{userId}" : _currentUser.Username.Trim();
            var actorRole = _currentUser.RoleCodes.Count > 0 ? _currentUser.RoleCodes[0] : SecurityConstants.STUDENT;
            var deptId = request.DepartmentId is > 0 ? request.DepartmentId : _currentUser.DepartmentId;

            var sanitized = new CreateHelpdeskTicketRequest
            {
                DepartmentId = deptId,
                Category = category,
                Priority = priority,
                Subject = subject,
                Description = description
            };

            var ticketId = await _repository.CreateTicketAsync(userId, actorName, actorRole, sanitized, cancellationToken).ConfigureAwait(false);

            await CommunicationServiceHelpers.TryAuditAsync(
                _auditService,
                _currentUser,
                "CREATE_HELPDESK_TICKET",
                "comm.HelpdeskTickets",
                ticketId,
                null,
                new { Category = category, Priority = priority, Subject = subject, DepartmentId = deptId },
                cancellationToken).ConfigureAwait(false);

            return ticketId;
        }

        public async Task<IReadOnlyList<HelpdeskTicketDto>> ListTicketsAsync(
            string? status = null,
            string? category = null,
            string? priority = null,
            long? departmentId = null,
            long? raisedByUserId = null,
            long? assignedToUserId = null,
            string? searchTerm = null,
            int maxRows = 100,
            CancellationToken cancellationToken = default)
        {
            var userId = CommunicationServiceHelpers.RequireUserId(_currentUser, "Authenticated user identity is required to list helpdesk tickets.");
            var normalizedStatus = CommunicationServiceHelpers.NormalizeOptionalAllowed(status, HelpdeskStatuses.All, nameof(status));
            var normalizedCategory = CommunicationServiceHelpers.NormalizeOptionalAllowed(category, HelpdeskCategories.All, nameof(category));
            var normalizedPriority = CommunicationServiceHelpers.NormalizeOptionalAllowed(priority, HelpdeskPriorities.All, nameof(priority));

            if (CommunicationServiceHelpers.IsAdminStaff(_currentUser))
            {
                return await _repository.ListTicketsAsync(
                    normalizedStatus,
                    normalizedCategory,
                    normalizedPriority,
                    departmentId,
                    raisedByUserId,
                    assignedToUserId,
                    scopeUserId: null,
                    scopeDepartmentId: null,
                    actorUserId: userId,
                    searchTerm: searchTerm,
                    maxRows: maxRows,
                    cancellationToken: cancellationToken).ConfigureAwait(false);
            }

            if (_currentUser!.IsInRole(SecurityConstants.HOD) && _currentUser.DepartmentId.HasValue)
            {
                var hodDeptId = _currentUser.DepartmentId.Value;
                if (departmentId.HasValue && departmentId.Value != hodDeptId)
                {
                    throw new UnauthorizedAccessException("HOD cannot query helpdesk tickets from another department.");
                }

                return await _repository.ListTicketsAsync(
                    normalizedStatus,
                    normalizedCategory,
                    normalizedPriority,
                    departmentId,
                    raisedByUserId,
                    assignedToUserId,
                    scopeUserId: null,
                    scopeDepartmentId: hodDeptId,
                    actorUserId: userId,
                    searchTerm: searchTerm,
                    maxRows: maxRows,
                    cancellationToken: cancellationToken).ConfigureAwait(false);
            }

            if (raisedByUserId.HasValue && raisedByUserId.Value != userId)
            {
                throw new UnauthorizedAccessException("You can view only your own helpdesk tickets.");
            }

            return await _repository.ListTicketsAsync(
                normalizedStatus,
                normalizedCategory,
                normalizedPriority,
                departmentId,
                raisedByUserId: null,
                assignedToUserId: assignedToUserId,
                scopeUserId: userId,
                scopeDepartmentId: null,
                actorUserId: userId,
                searchTerm: searchTerm,
                maxRows: maxRows,
                cancellationToken: cancellationToken).ConfigureAwait(false);
        }

        public async Task<HelpdeskTicketDetailDto> GetTicketDetailAsync(long ticketId, CancellationToken cancellationToken = default)
        {
            if (ticketId <= 0)
            {
                throw new ArgumentException("Valid TicketId is required.", nameof(ticketId));
            }

            var userId = CommunicationServiceHelpers.RequireUserId(_currentUser, "Authenticated user identity is required to inspect ticket details.");
            var ticket = await _repository.GetTicketByIdAsync(ticketId, cancellationToken).ConfigureAwait(false);
            if (ticket == null)
            {
                throw new KeyNotFoundException($"Helpdesk ticket {ticketId} was not found.");
            }

            var isManager = EnsureCanAccessTicket(ticket, userId);
            var comments = await _repository.ListCommentsAsync(ticketId, includeInternal: isManager, cancellationToken).ConfigureAwait(false);

            return new HelpdeskTicketDetailDto
            {
                Ticket = ticket,
                Comments = comments.ToList()
            };
        }

        public async Task<long> AddCommentAsync(long ticketId, AddHelpdeskCommentRequest request, CancellationToken cancellationToken = default)
        {
            if (ticketId <= 0)
            {
                throw new ArgumentException("Valid TicketId is required.", nameof(ticketId));
            }

            ArgumentNullException.ThrowIfNull(request);
            var userId = CommunicationServiceHelpers.RequireUserId(_currentUser, "Authenticated user identity is required to comment on a ticket.");
            var commentText = CommunicationServiceHelpers.RequireText(request.CommentText, nameof(request.CommentText), 2000);

            var ticket = await _repository.GetTicketByIdAsync(ticketId, cancellationToken).ConfigureAwait(false);
            if (ticket == null)
            {
                throw new KeyNotFoundException($"Helpdesk ticket {ticketId} was not found.");
            }

            var isManager = EnsureCanAccessTicket(ticket, userId);

            if (string.Equals(ticket.Status, HelpdeskStatuses.Closed, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Cannot add comments to a closed ticket. Reopen the ticket first.");
            }

            if (request.IsInternalNote && !isManager)
            {
                throw new UnauthorizedAccessException("Only authorized staff handlers can post internal helpdesk notes.");
            }

            var authorName = string.IsNullOrWhiteSpace(_currentUser!.Username) ? $"user-{userId}" : _currentUser.Username.Trim();
            var authorRole = _currentUser.RoleCodes.Count > 0 ? _currentUser.RoleCodes[0] : SecurityConstants.STUDENT;

            var commentId = await _repository.AddCommentAsync(
                ticketId,
                userId,
                authorName,
                authorRole,
                commentText,
                request.IsInternalNote,
                cancellationToken).ConfigureAwait(false);

            await CommunicationServiceHelpers.TryAuditAsync(
                _auditService,
                _currentUser,
                "ADD_HELPDESK_COMMENT",
                "comm.HelpdeskTicketComments",
                commentId,
                null,
                new { TicketId = ticketId, IsInternalNote = request.IsInternalNote },
                cancellationToken).ConfigureAwait(false);

            if (!request.IsInternalNote && _inAppRepository != null)
            {
                if (userId != ticket.RaisedByUserId)
                {
                    await _inAppRepository.CreateForUserAsync(
                        ticket.RaisedByUserId,
                        $"Reply on Ticket {ticket.TicketNumber}",
                        $"{authorName} replied: {CommunicationServiceHelpers.SafeTruncate(commentText, 220)}",
                        InAppNotificationCategories.Helpdesk,
                        "/Communication?tab=helpdesk",
                        null,
                        _currentUser.CorrelationId,
                        cancellationToken).ConfigureAwait(false);
                }
                else if (ticket.AssignedToUserId.HasValue && ticket.AssignedToUserId.Value != userId)
                {
                    await _inAppRepository.CreateForUserAsync(
                        ticket.AssignedToUserId.Value,
                        $"Applicant Reply on {ticket.TicketNumber}",
                        $"{authorName} added a reply on ticket {ticket.TicketNumber}.",
                        InAppNotificationCategories.Helpdesk,
                        "/Communication?tab=helpdesk",
                        null,
                        _currentUser.CorrelationId,
                        cancellationToken).ConfigureAwait(false);
                }
            }

            return commentId;
        }

        public async Task<int> UpdateTicketStatusAsync(
            long ticketId,
            UpdateHelpdeskTicketStatusRequest request,
            CancellationToken cancellationToken = default)
        {
            if (ticketId <= 0)
            {
                throw new ArgumentException("Valid TicketId is required.", nameof(ticketId));
            }

            ArgumentNullException.ThrowIfNull(request);
            var userId = CommunicationServiceHelpers.RequireUserId(_currentUser, "Authenticated user identity is required to update ticket status.");
            var newStatus = CommunicationServiceHelpers.NormalizeAllowed(request.NewStatus, HelpdeskStatuses.All, nameof(request.NewStatus));

            var ticket = await _repository.GetTicketByIdAsync(ticketId, cancellationToken).ConfigureAwait(false);
            if (ticket == null)
            {
                throw new KeyNotFoundException($"Helpdesk ticket {ticketId} was not found.");
            }

            var isManager = EnsureCanAccessTicket(ticket, userId);

            if (!isManager)
            {
                if (request.AssignedToUserId.HasValue || !string.IsNullOrWhiteSpace(request.AssignedToName))
                {
                    throw new UnauthorizedAccessException("Only authorized staff handlers can assign helpdesk tickets.");
                }

                if (newStatus != HelpdeskStatuses.Closed && newStatus != HelpdeskStatuses.Reopened)
                {
                    throw new UnauthorizedAccessException("Ticket raisers can only close or reopen their own tickets.");
                }
            }

            if (!IsValidStatusTransition(ticket.Status, newStatus))
            {
                throw new InvalidOperationException($"Cannot transition helpdesk ticket from '{ticket.Status}' to '{newStatus}'.");
            }

            var resolutionNotes = CommunicationServiceHelpers.SafeTruncate(request.ResolutionNotes, 1000);
            var updated = await _repository.UpdateTicketStatusAsync(
                ticketId,
                newStatus,
                isManager ? request.AssignedToUserId : null,
                isManager ? CommunicationServiceHelpers.SafeTruncate(request.AssignedToName, 150) : null,
                resolutionNotes,
                cancellationToken).ConfigureAwait(false);

            await CommunicationServiceHelpers.TryAuditAsync(
                _auditService,
                _currentUser,
                "UPDATE_HELPDESK_STATUS",
                "comm.HelpdeskTickets",
                ticketId,
                new { ticket.Status, ticket.AssignedToUserId, ticket.ResolutionNotes },
                new { Status = newStatus, AssignedToUserId = request.AssignedToUserId, ResolutionNotes = resolutionNotes },
                cancellationToken).ConfigureAwait(false);

            if (_inAppRepository != null && ticket.RaisedByUserId != userId)
            {
                await _inAppRepository.CreateForUserAsync(
                    ticket.RaisedByUserId,
                    $"Ticket {ticket.TicketNumber} {newStatus}",
                    $"Your helpdesk ticket '{ticket.Subject}' is now {newStatus}.",
                    InAppNotificationCategories.Helpdesk,
                    "/Communication?tab=helpdesk",
                    null,
                    _currentUser?.CorrelationId,
                    cancellationToken).ConfigureAwait(false);
            }

            return updated;
        }

        private bool EnsureCanAccessTicket(HelpdeskTicketDto ticket, long callerUserId)
        {
            if (CommunicationServiceHelpers.IsAdminStaff(_currentUser))
            {
                return true;
            }

            if (_currentUser!.IsInRole(SecurityConstants.HOD)
                && _currentUser.DepartmentId.HasValue
                && ticket.DepartmentId == _currentUser.DepartmentId.Value)
            {
                return true;
            }

            if (ticket.AssignedToUserId == callerUserId)
            {
                return true;
            }

            if (ticket.RaisedByUserId == callerUserId)
            {
                return false;
            }

            throw new UnauthorizedAccessException("You are not authorized to access or modify this helpdesk ticket.");
        }

        private static bool IsValidStatusTransition(string currentStatus, string nextStatus)
        {
            return currentStatus switch
            {
                HelpdeskStatuses.Open => nextStatus is HelpdeskStatuses.InProgress or HelpdeskStatuses.AwaitingInfo or HelpdeskStatuses.Resolved or HelpdeskStatuses.Closed,
                HelpdeskStatuses.InProgress => nextStatus is HelpdeskStatuses.AwaitingInfo or HelpdeskStatuses.Resolved or HelpdeskStatuses.Closed,
                HelpdeskStatuses.AwaitingInfo => nextStatus is HelpdeskStatuses.InProgress or HelpdeskStatuses.Resolved or HelpdeskStatuses.Closed,
                HelpdeskStatuses.Resolved => nextStatus is HelpdeskStatuses.Closed or HelpdeskStatuses.Reopened,
                HelpdeskStatuses.Reopened => nextStatus is HelpdeskStatuses.InProgress or HelpdeskStatuses.AwaitingInfo or HelpdeskStatuses.Resolved or HelpdeskStatuses.Closed,
                HelpdeskStatuses.Closed => nextStatus is HelpdeskStatuses.Reopened,
                _ => false
            };
        }
    }
}
