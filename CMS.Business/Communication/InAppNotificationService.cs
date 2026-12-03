// Author: Anushka
// Date: 2026-12-03
// Purpose: Implements per-user In-App Notification Bell queries, unread counters, IDOR-guarded mark-read, and broadcasts (FR-COM-02).

using CMS.Business.Common;
using CMS.DataAccess.Communication;
using CMS.Models.Common;
using CMS.Models.Communication;

namespace CMS.Business.Communication
{
    public interface IInAppNotificationService
    {
        Task<IReadOnlyList<InAppNotificationDto>> ListMyNotificationsAsync(
            bool? unreadOnly = null,
            string? category = null,
            int maxRows = 50,
            CancellationToken cancellationToken = default);

        Task<int> GetMyUnreadCountAsync(CancellationToken cancellationToken = default);

        Task<int> MarkAsReadAsync(long inAppNotificationId, CancellationToken cancellationToken = default);

        Task<int> MarkAllAsReadAsync(CancellationToken cancellationToken = default);

        Task<int> CreateNotificationAsync(CreateInAppNotificationRequest request, CancellationToken cancellationToken = default);
    }

    public sealed class InAppNotificationService : IInAppNotificationService
    {
        private readonly IInAppNotificationRepository _repository;
        private readonly ICurrentUserContext? _currentUser;
        private readonly IAuditService? _auditService;

        public InAppNotificationService(
            IInAppNotificationRepository repository,
            ICurrentUserContext? currentUser = null,
            IAuditService? auditService = null)
        {
            ArgumentNullException.ThrowIfNull(repository);
            _repository = repository;
            _currentUser = currentUser;
            _auditService = auditService;
        }

        public Task<IReadOnlyList<InAppNotificationDto>> ListMyNotificationsAsync(
            bool? unreadOnly = null,
            string? category = null,
            int maxRows = 50,
            CancellationToken cancellationToken = default)
        {
            var userId = CommunicationServiceHelpers.RequireUserId(_currentUser, "Authenticated user identity is required to view notifications.");
            var normalizedCategory = CommunicationServiceHelpers.NormalizeOptionalAllowed(category, InAppNotificationCategories.All, nameof(category));
            return _repository.ListByUserAsync(userId, unreadOnly, normalizedCategory, maxRows, cancellationToken);
        }

        public Task<int> GetMyUnreadCountAsync(CancellationToken cancellationToken = default)
        {
            var userId = CommunicationServiceHelpers.RequireUserId(_currentUser, "Authenticated user identity is required to fetch unread notification count.");
            return _repository.GetUnreadCountAsync(userId, cancellationToken);
        }

        public async Task<int> MarkAsReadAsync(long inAppNotificationId, CancellationToken cancellationToken = default)
        {
            if (inAppNotificationId <= 0)
            {
                throw new ArgumentException("Valid InAppNotificationId is required.", nameof(inAppNotificationId));
            }

            var userId = CommunicationServiceHelpers.RequireUserId(_currentUser, "Authenticated user identity is required.");
            var existing = await _repository.GetByIdAsync(inAppNotificationId, cancellationToken).ConfigureAwait(false);
            if (existing == null)
            {
                throw new KeyNotFoundException($"Notification {inAppNotificationId} was not found.");
            }

            if (existing.UserId != userId)
            {
                throw new UnauthorizedAccessException("You cannot mark another user's notification as read.");
            }

            return await _repository.MarkReadAsync(userId, inAppNotificationId, cancellationToken).ConfigureAwait(false);
        }

        public Task<int> MarkAllAsReadAsync(CancellationToken cancellationToken = default)
        {
            var userId = CommunicationServiceHelpers.RequireUserId(_currentUser, "Authenticated user identity is required.");
            return _repository.MarkReadAsync(userId, null, cancellationToken);
        }

        public async Task<int> CreateNotificationAsync(CreateInAppNotificationRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var title = CommunicationServiceHelpers.RequireText(request.Title, nameof(request.Title), 200);
            var message = CommunicationServiceHelpers.RequireText(request.Message, nameof(request.Message), 1000);
            var category = CommunicationServiceHelpers.NormalizeAllowed(request.Category, InAppNotificationCategories.All, nameof(request.Category));
            var linkUrl = CommunicationServiceHelpers.SafeTruncate(request.LinkUrl, 300);

            if (CommunicationServiceHelpers.IsAuthenticated(_currentUser))
            {
                if (!CommunicationServiceHelpers.CanManageCommunication(_currentUser))
                {
                    throw new UnauthorizedAccessException("You are not authorized to send in-app notifications.");
                }

                if (!CommunicationServiceHelpers.IsAdminStaff(_currentUser)
                    && _currentUser!.IsInRole(SecurityConstants.HOD)
                    && _currentUser.DepartmentId.HasValue
                    && request.DepartmentId.HasValue
                    && request.DepartmentId.Value != _currentUser.DepartmentId.Value)
                {
                    throw new UnauthorizedAccessException("HOD cannot broadcast notifications to another department.");
                }
            }

            if (request.UserId.HasValue && request.UserId.Value > 0)
            {
                var notificationId = await _repository.CreateForUserAsync(
                    request.UserId.Value,
                    title,
                    message,
                    category,
                    linkUrl,
                    null,
                    _currentUser?.CorrelationId,
                    cancellationToken).ConfigureAwait(false);

                await CommunicationServiceHelpers.TryAuditAsync(
                    _auditService,
                    _currentUser,
                    "CREATE_INAPP_NOTIFICATION",
                    "comm.InAppNotifications",
                    notificationId,
                    null,
                    new { TargetUserId = request.UserId.Value, Title = title, Category = category },
                    cancellationToken).ConfigureAwait(false);

                return 1;
            }

            var targetRole = string.IsNullOrWhiteSpace(request.TargetRoleCode)
                ? "ALL"
                : request.TargetRoleCode.Trim().ToUpperInvariant();

            if (targetRole != "ALL" && !SecurityConstants.Roles.All.Contains(targetRole, StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException($"Unsupported TargetRoleCode '{request.TargetRoleCode}'.", nameof(request));
            }

            var effectiveDeptId = !CommunicationServiceHelpers.IsAdminStaff(_currentUser)
                && _currentUser?.IsInRole(SecurityConstants.HOD) == true
                && _currentUser.DepartmentId.HasValue
                ? _currentUser.DepartmentId.Value
                : request.DepartmentId;

            var createdCount = await _repository.BroadcastAsync(
                targetRole,
                effectiveDeptId,
                title,
                message,
                category,
                linkUrl,
                _currentUser?.CorrelationId,
                cancellationToken).ConfigureAwait(false);

            await CommunicationServiceHelpers.TryAuditAsync(
                _auditService,
                _currentUser,
                "BROADCAST_INAPP_NOTIFICATION",
                "comm.InAppNotifications",
                targetRole,
                null,
                new { TargetRoleCode = targetRole, DepartmentId = effectiveDeptId, Title = title, CreatedCount = createdCount },
                cancellationToken).ConfigureAwait(false);

            return createdCount;
        }
    }
}
