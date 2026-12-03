// Author: Anushka
// Date: 2026-12-03
// Purpose: REST API controller for targeted notices and circulars (FR-COM-01) with RBAC and audience scoping.

using CMS.Business.Communication;
using CMS.Models.Common;
using CMS.Models.Communication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CMS.Api.Controllers.Communication
{
    [ApiController]
    [Authorize]
    [Route("api/v1/communication/notices")]
    public sealed class NoticesController : CommunicationApiControllerBase
    {
        private readonly INoticeService _service;

        public NoticesController(INoticeService service, IServiceProvider serviceProvider)
            : base(serviceProvider)
        {
            ArgumentNullException.ThrowIfNull(service);
            _service = service;
        }

        [HttpGet]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<NoticeDto>>>> ListNotices(
            [FromQuery] string? status,
            [FromQuery] string? category,
            [FromQuery] string? priority,
            [FromQuery] long? academicYearId,
            [FromQuery] string? roleCode,
            [FromQuery] long? departmentId,
            [FromQuery] long? programId,
            [FromQuery] string? batchLabel,
            [FromQuery] bool managementView = false,
            [FromQuery] bool includeExpired = false,
            [FromQuery] string? searchTerm = null,
            [FromQuery] int maxRows = 100,
            CancellationToken cancellationToken = default)
        {
            var items = await _service
                .ListNoticesAsync(
                    status,
                    category,
                    priority,
                    academicYearId,
                    roleCode,
                    departmentId,
                    programId,
                    batchLabel,
                    managementView,
                    includeExpired,
                    searchTerm,
                    maxRows,
                    cancellationToken)
                .ConfigureAwait(false);

            return Ok(ApiEnvelope<IReadOnlyList<NoticeDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpGet("{noticeId:long}")]
        public async Task<ActionResult<ApiEnvelope<NoticeDto>>> GetNoticeById(
            long noticeId,
            CancellationToken cancellationToken)
        {
            var notice = await _service.GetNoticeByIdAsync(noticeId, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<NoticeDto>.Ok(notice, GetCorrelationId()));
        }

        [HttpPost]
        [Authorize(Policy = "RequireCommManage")]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertNotice(
            [FromBody] UpsertNoticeRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            var id = await _service.UpsertNoticeAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
        }

        [HttpPatch("{noticeId:long}/status")]
        [Authorize(Policy = "RequireCommManage")]
        public async Task<ActionResult<ApiEnvelope<int>>> UpdateNoticeStatus(
            long noticeId,
            [FromBody] UpdateNoticeStatusRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            var updated = await _service.UpdateNoticeStatusAsync(noticeId, request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<int>.Ok(updated, GetCorrelationId()));
        }
    }
}
