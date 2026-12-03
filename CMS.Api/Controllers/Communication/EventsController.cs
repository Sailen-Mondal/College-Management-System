// Author: Anushka
// Date: 2026-12-03
// Purpose: REST API controller for Academic Events Calendar CRUD, date-range filtering, and status updates (FR-COM-03).

using CMS.Business.Communication;
using CMS.Models.Common;
using CMS.Models.Communication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CMS.Api.Controllers.Communication
{
    [ApiController]
    [Authorize]
    [Route("api/v1/communication/events")]
    public sealed class EventsController : CommunicationApiControllerBase
    {
        private readonly IAcademicEventService _service;

        public EventsController(IAcademicEventService service, IServiceProvider serviceProvider)
            : base(serviceProvider)
        {
            ArgumentNullException.ThrowIfNull(service);
            _service = service;
        }

        [HttpGet]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<AcademicEventDto>>>> ListEvents(
            [FromQuery] long? academicYearId,
            [FromQuery] long? departmentId,
            [FromQuery] string? eventType,
            [FromQuery] string? status,
            [FromQuery] DateTime? fromUtc,
            [FromQuery] DateTime? toUtc,
            [FromQuery] bool includeCancelled = false,
            [FromQuery] int maxRows = 150,
            CancellationToken cancellationToken = default)
        {
            var items = await _service
                .ListEventsAsync(academicYearId, departmentId, eventType, status, fromUtc, toUtc, includeCancelled, maxRows, cancellationToken)
                .ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<AcademicEventDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpGet("{academicEventId:long}")]
        public async Task<ActionResult<ApiEnvelope<AcademicEventDto>>> GetEventById(
            long academicEventId,
            CancellationToken cancellationToken)
        {
            var ev = await _service.GetEventByIdAsync(academicEventId, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<AcademicEventDto>.Ok(ev, GetCorrelationId()));
        }

        [HttpPost]
        [Authorize(Policy = "RequireCommManage")]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertEvent(
            [FromBody] UpsertAcademicEventRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            var id = await _service.UpsertEventAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
        }

        [HttpPatch("{academicEventId:long}/status")]
        [Authorize(Policy = "RequireCommManage")]
        public async Task<ActionResult<ApiEnvelope<int>>> UpdateEventStatus(
            long academicEventId,
            [FromBody] UpdateAcademicEventStatusRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            var updated = await _service.UpdateEventStatusAsync(academicEventId, request.NewStatus, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<int>.Ok(updated, GetCorrelationId()));
        }
    }
}
