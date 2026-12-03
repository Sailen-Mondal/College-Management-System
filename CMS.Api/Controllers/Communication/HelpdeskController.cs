// Author: Anushka
// Date: 2026-12-03
// Purpose: REST API controller for Helpdesk/Grievance ticket lifecycle and threaded comments with IDOR enforcement (FR-COM-04).

using CMS.Business.Communication;
using CMS.Models.Common;
using CMS.Models.Communication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CMS.Api.Controllers.Communication
{
    [ApiController]
    [Authorize]
    [Route("api/v1/communication/helpdesk")]
    public sealed class HelpdeskController : CommunicationApiControllerBase
    {
        private readonly IHelpdeskService _service;

        public HelpdeskController(IHelpdeskService service, IServiceProvider serviceProvider)
            : base(serviceProvider)
        {
            ArgumentNullException.ThrowIfNull(service);
            _service = service;
        }

        [HttpGet("tickets")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<HelpdeskTicketDto>>>> ListTickets(
            [FromQuery] string? status,
            [FromQuery] string? category,
            [FromQuery] string? priority,
            [FromQuery] long? departmentId,
            [FromQuery] long? raisedByUserId,
            [FromQuery] long? assignedToUserId,
            [FromQuery] string? searchTerm,
            [FromQuery] int maxRows = 100,
            CancellationToken cancellationToken = default)
        {
            var items = await _service
                .ListTicketsAsync(status, category, priority, departmentId, raisedByUserId, assignedToUserId, searchTerm, maxRows, cancellationToken)
                .ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<HelpdeskTicketDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpGet("tickets/{ticketId:long}")]
        public async Task<ActionResult<ApiEnvelope<HelpdeskTicketDetailDto>>> GetTicketDetail(
            long ticketId,
            CancellationToken cancellationToken)
        {
            var detail = await _service.GetTicketDetailAsync(ticketId, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<HelpdeskTicketDetailDto>.Ok(detail, GetCorrelationId()));
        }

        [HttpPost("tickets")]
        public async Task<ActionResult<ApiEnvelope<long>>> CreateTicket(
            [FromBody] CreateHelpdeskTicketRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            var id = await _service.CreateTicketAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
        }

        [HttpPost("tickets/{ticketId:long}/comments")]
        public async Task<ActionResult<ApiEnvelope<long>>> AddComment(
            long ticketId,
            [FromBody] AddHelpdeskCommentRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                var id = await _service.AddCommentAsync(ticketId, request, cancellationToken).ConfigureAwait(false);
                return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<long>.Fail(
                    "Helpdesk Ticket Closed",
                    StatusCodes.Status409Conflict,
                    ex.Message,
                    GetCorrelationId(),
                    HttpContext.Request.Path.Value));
            }
        }

        [HttpPatch("tickets/{ticketId:long}/status")]
        public async Task<ActionResult<ApiEnvelope<int>>> UpdateTicketStatus(
            long ticketId,
            [FromBody] UpdateHelpdeskTicketStatusRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                var updated = await _service.UpdateTicketStatusAsync(ticketId, request, cancellationToken).ConfigureAwait(false);
                return Ok(ApiEnvelope<int>.Ok(updated, GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<int>.Fail(
                    "Invalid Ticket Status Transition",
                    StatusCodes.Status409Conflict,
                    ex.Message,
                    GetCorrelationId(),
                    HttpContext.Request.Path.Value));
            }
        }
    }
}
