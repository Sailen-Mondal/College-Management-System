// Author: Anushka
// Date: 2026-12-03
// Purpose: REST API controller for user-scoped In-App Notification Bell, unread badge, mark-read, and staff broadcasts (FR-COM-02).

using CMS.Business.Communication;
using CMS.Models.Common;
using CMS.Models.Communication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CMS.Api.Controllers.Communication
{
    [ApiController]
    [Authorize]
    [Route("api/v1/communication/notifications")]
    public sealed class NotificationsController : CommunicationApiControllerBase
    {
        private readonly IInAppNotificationService _service;

        public NotificationsController(IInAppNotificationService service, IServiceProvider serviceProvider)
            : base(serviceProvider)
        {
            ArgumentNullException.ThrowIfNull(service);
            _service = service;
        }

        [HttpGet]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<InAppNotificationDto>>>> ListMyNotifications(
            [FromQuery] bool? unreadOnly,
            [FromQuery] string? category,
            [FromQuery] int maxRows = 50,
            CancellationToken cancellationToken = default)
        {
            var items = await _service
                .ListMyNotificationsAsync(unreadOnly, category, maxRows, cancellationToken)
                .ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<InAppNotificationDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpGet("unread-count")]
        public async Task<ActionResult<ApiEnvelope<UnreadNotificationCountDto>>> GetUnreadCount(
            CancellationToken cancellationToken)
        {
            var count = await _service.GetMyUnreadCountAsync(cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<UnreadNotificationCountDto>.Ok(
                new UnreadNotificationCountDto { UnreadCount = count },
                GetCorrelationId()));
        }

        [HttpPost("{inAppNotificationId:long}/read")]
        public async Task<ActionResult<ApiEnvelope<int>>> MarkAsRead(
            long inAppNotificationId,
            CancellationToken cancellationToken)
        {
            var updated = await _service.MarkAsReadAsync(inAppNotificationId, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<int>.Ok(updated, GetCorrelationId()));
        }

        [HttpPost("read-all")]
        public async Task<ActionResult<ApiEnvelope<int>>> MarkAllAsRead(
            CancellationToken cancellationToken)
        {
            var updated = await _service.MarkAllAsReadAsync(cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<int>.Ok(updated, GetCorrelationId()));
        }

        [HttpPost]
        [Authorize(Policy = "RequireCommManage")]
        public async Task<ActionResult<ApiEnvelope<int>>> CreateNotification(
            [FromBody] CreateInAppNotificationRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            var createdCount = await _service.CreateNotificationAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<int>.Ok(createdCount, GetCorrelationId()));
        }
    }
}
