// Author: Anushka
// Date: 2026-12-03
// Purpose: REST API controller for Module 13 Student and Parent Portal (FR-POR-01..04).

using CMS.Business.Portal;
using CMS.Models.Common;
using CMS.Models.Portal;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CMS.Api.Controllers.Portal
{
    [ApiController]
    [Authorize]
    [Route("api/v1/portal")]
    public sealed class PortalController : ControllerBase
    {
        private readonly IPortalService _service;

        public PortalController(IPortalService service)
        {
            ArgumentNullException.ThrowIfNull(service);
            _service = service;
        }

        [HttpGet("dashboard")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD + "," + SecurityConstants.STUDENT + "," + SecurityConstants.PARENT)]
        public async Task<ActionResult<ApiEnvelope<StudentPortalDashboardDto>>> GetDashboard([FromQuery] long? studentId, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<StudentPortalDashboardDto>.Ok(await _service.GetDashboardAsync(studentId, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpGet("profile-requests")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD + "," + SecurityConstants.STUDENT + "," + SecurityConstants.PARENT)]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<ProfileUpdateRequestDto>>>> ListProfileRequests([FromQuery] long? studentId, [FromQuery] string? status, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<IReadOnlyList<ProfileUpdateRequestDto>>.Ok(await _service.ListProfileRequestsAsync(studentId, status, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost("profile-requests")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.STUDENT + "," + SecurityConstants.PARENT)]
        public async Task<ActionResult<ApiEnvelope<long>>> SubmitProfileRequest([FromBody] SubmitProfileUpdateRequest request, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<long>.Ok(await _service.SubmitProfileRequestAsync(request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost("profile-requests/{requestId:long}/review")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR)]
        public async Task<ActionResult<ApiEnvelope<int>>> ReviewProfileRequest(long requestId, [FromBody] ReviewProfileUpdateRequest request, CancellationToken cancellationToken)
        {
            try
            {
                return Ok(ApiEnvelope<int>.Ok(await _service.ReviewProfileRequestAsync(requestId, request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<int>.Fail("Profile Review Conflict", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        private string GetCorrelationId()
            => HttpContext.Items.TryGetValue(SecurityConstants.CorrelationIdHeader, out var v) ? v?.ToString() ?? HttpContext.TraceIdentifier : HttpContext.TraceIdentifier;
    }
}
