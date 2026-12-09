// Author: Anushka
// Date: 2026-12-03
// Purpose: REST API controller for Module 11 Hostel and Transport management.

using CMS.Business.HostelTransport;
using CMS.Models.Common;
using CMS.Models.HostelTransport;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CMS.Api.Controllers.HostelTransport
{
    [ApiController]
    [Authorize]
    [Route("api/v1/hostel-transport")]
    public sealed class HostelTransportController : ControllerBase
    {
        private readonly IHostelTransportService _service;
        private readonly IServiceProvider _serviceProvider;

        public HostelTransportController(IHostelTransportService service, IServiceProvider serviceProvider)
        {
            ArgumentNullException.ThrowIfNull(service);
            ArgumentNullException.ThrowIfNull(serviceProvider);
            _service = service;
            _serviceProvider = serviceProvider;
        }

        [HttpGet("hostels")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<HostelDto>>>> ListHostels([FromQuery] bool? activeOnly = true, CancellationToken cancellationToken = default)
            => Ok(ApiEnvelope<IReadOnlyList<HostelDto>>.Ok(await _service.ListHostelsAsync(activeOnly, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost("hostels")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.WARDEN)]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertHostel([FromBody] UpsertHostelRequest request, CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<long>.Ok(await _service.UpsertHostelAsync(request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));
        }

        [HttpGet("hostel-rooms")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<HostelRoomDto>>>> ListRooms([FromQuery] long? hostelId, [FromQuery] bool availableOnly = false, CancellationToken cancellationToken = default)
            => Ok(ApiEnvelope<IReadOnlyList<HostelRoomDto>>.Ok(await _service.ListHostelRoomsAsync(hostelId, availableOnly, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost("hostel-rooms")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.WARDEN)]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertRoom([FromBody] UpsertHostelRoomRequest request, CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<long>.Ok(await _service.UpsertHostelRoomAsync(request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));
        }

        [HttpGet("hostel-allocations")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<HostelAllocationDto>>>> ListHostelAllocations([FromQuery] long? hostelId, [FromQuery] long? academicYearId, [FromQuery] long? studentId, [FromQuery] string? status, CancellationToken cancellationToken = default)
            => Ok(ApiEnvelope<IReadOnlyList<HostelAllocationDto>>.Ok(await _service.ListHostelAllocationsAsync(hostelId, academicYearId, studentId, status, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost("hostel-allocations")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.WARDEN)]
        public async Task<ActionResult<ApiEnvelope<HostelAllocationResultDto>>> AllocateBed([FromBody] AllocateHostelBedRequest request, CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                return Ok(ApiEnvelope<HostelAllocationResultDto>.Ok(await _service.AllocateHostelBedAsync(request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<HostelAllocationResultDto>.Fail("Hostel Allocation Conflict", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpPost("hostel-allocations/{allocationId:long}/vacate")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.WARDEN)]
        public async Task<ActionResult<ApiEnvelope<int>>> VacateBed(long allocationId, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<int>.Ok(await _service.VacateHostelBedAsync(allocationId, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpGet("hostel-charges")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<HostelFeeChargeDto>>>> ListHostelCharges([FromQuery] long? academicYearId, [FromQuery] long? studentId, [FromQuery] string? billingMonth, CancellationToken cancellationToken = default)
            => Ok(ApiEnvelope<IReadOnlyList<HostelFeeChargeDto>>.Ok(await _service.ListHostelChargesAsync(academicYearId, studentId, billingMonth, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost("hostel-charges/generate")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.WARDEN)]
        public async Task<ActionResult<ApiEnvelope<int>>> GenerateHostelCharges([FromBody] GenerateHostelChargesRequest request, CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<int>.Ok(await _service.GenerateHostelChargesAsync(request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));
        }

        [HttpGet("routes")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<TransportRouteDto>>>> ListRoutes([FromQuery] bool? activeOnly = true, CancellationToken cancellationToken = default)
            => Ok(ApiEnvelope<IReadOnlyList<TransportRouteDto>>.Ok(await _service.ListTransportRoutesAsync(activeOnly, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost("routes")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.WARDEN)]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertRoute([FromBody] UpsertTransportRouteRequest request, CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<long>.Ok(await _service.UpsertTransportRouteAsync(request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));
        }

        [HttpGet("stops")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<TransportStopDto>>>> ListStops([FromQuery] long? routeId, CancellationToken cancellationToken = default)
            => Ok(ApiEnvelope<IReadOnlyList<TransportStopDto>>.Ok(await _service.ListTransportStopsAsync(routeId, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost("stops")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.WARDEN)]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertStop([FromBody] UpsertTransportStopRequest request, CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<long>.Ok(await _service.UpsertTransportStopAsync(request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));
        }

        [HttpGet("vehicles")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<TransportVehicleDto>>>> ListVehicles([FromQuery] long? routeId, CancellationToken cancellationToken = default)
            => Ok(ApiEnvelope<IReadOnlyList<TransportVehicleDto>>.Ok(await _service.ListTransportVehiclesAsync(routeId, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost("vehicles")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.WARDEN)]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertVehicle([FromBody] UpsertTransportVehicleRequest request, CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<long>.Ok(await _service.UpsertTransportVehicleAsync(request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));
        }

        [HttpGet("transport-allocations")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<TransportAllocationDto>>>> ListTransportAllocations([FromQuery] long? routeId, [FromQuery] long? academicYearId, [FromQuery] long? studentId, [FromQuery] string? status, CancellationToken cancellationToken = default)
            => Ok(ApiEnvelope<IReadOnlyList<TransportAllocationDto>>.Ok(await _service.ListTransportAllocationsAsync(routeId, academicYearId, studentId, status, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost("transport-allocations")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.WARDEN)]
        public async Task<ActionResult<ApiEnvelope<TransportAllocationResultDto>>> AssignTransport([FromBody] AssignTransportPassRequest request, CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                return Ok(ApiEnvelope<TransportAllocationResultDto>.Ok(await _service.AssignTransportPassAsync(request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<TransportAllocationResultDto>.Fail("Transport Allocation Conflict", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpPost("transport-allocations/{transportAllocationId:long}/vacate")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.WARDEN)]
        public async Task<ActionResult<ApiEnvelope<int>>> VacateTransport(long transportAllocationId, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<int>.Ok(await _service.VacateTransportPassAsync(transportAllocationId, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        private async Task ValidateAsync<T>(T model, CancellationToken cancellationToken)
        {
            var validator = _serviceProvider.GetService<IValidator<T>>();
            if (validator != null)
            {
                await validator.ValidateAndThrowAsync(model, cancellationToken).ConfigureAwait(false);
            }
        }

        private string GetCorrelationId()
        {
            return HttpContext.Items.TryGetValue(SecurityConstants.CorrelationIdHeader, out var value)
                ? value?.ToString() ?? HttpContext.TraceIdentifier
                : HttpContext.TraceIdentifier;
        }
    }
}
