// Author: Anushka
// Date: 2026-12-03
// Purpose: REST API controller for Module 03 Admissions (public online apply/track + staff scrutiny & Open-First merit waterfall).

using CMS.Business.Admissions;
using CMS.Models.Admissions;
using CMS.Models.Common;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CMS.Api.Controllers.Admissions
{
    [ApiController]
    [Authorize]
    [Route("api/v1/admissions")]
    public sealed class AdmissionsController : ControllerBase
    {
        private readonly IAdmissionsService _service;
        private readonly IServiceProvider _serviceProvider;

        public AdmissionsController(IAdmissionsService service, IServiceProvider serviceProvider)
        {
            ArgumentNullException.ThrowIfNull(service);
            ArgumentNullException.ThrowIfNull(serviceProvider);
            _service = service;
            _serviceProvider = serviceProvider;
        }

        [AllowAnonymous]
        [HttpGet("cycles")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<AdmissionCycleDto>>>> ListCycles([FromQuery] long? academicYearId, [FromQuery] bool? activeOnly = true, CancellationToken cancellationToken = default)
            => Ok(ApiEnvelope<IReadOnlyList<AdmissionCycleDto>>.Ok(await _service.ListCyclesAsync(academicYearId, activeOnly, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost("cycles")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD)]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertCycle([FromBody] UpsertAdmissionCycleRequest request, CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<long>.Ok(await _service.UpsertCycleAsync(request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));
        }

        [HttpGet("applications")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD + "," + SecurityConstants.ACCOUNTANT)]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<AdmissionApplicationDto>>>> ListApplications(
            [FromQuery] long? cycleId,
            [FromQuery] long? programId,
            [FromQuery] string? scrutinyStatus,
            [FromQuery] string? category,
            [FromQuery] string? searchTerm,
            CancellationToken cancellationToken)
            => Ok(ApiEnvelope<IReadOnlyList<AdmissionApplicationDto>>.Ok(await _service.ListApplicationsAsync(cycleId, programId, scrutinyStatus, category, searchTerm, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [AllowAnonymous]
        [HttpGet("track")]
        public async Task<ActionResult<ApiEnvelope<AdmissionApplicationDto>>> TrackApplication([FromQuery] string applicationNo, [FromQuery] string mobile, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<AdmissionApplicationDto>.Ok(await _service.TrackApplicationAsync(applicationNo, mobile, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [AllowAnonymous]
        [HttpPost("apply")]
        public async Task<ActionResult<ApiEnvelope<SubmitApplicationResultDto>>> SubmitApplication([FromBody] SubmitApplicationRequest request, CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<SubmitApplicationResultDto>.Ok(await _service.SubmitApplicationAsync(request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));
        }

        [AllowAnonymous]
        [HttpPost("applications/{applicationId:long}/documents")]
        public async Task<ActionResult<ApiEnvelope<long>>> UploadDocument(
            long applicationId,
            [FromQuery] string documentType,
            IFormFile file,
            [FromQuery] string? applicationNo = null,
            [FromQuery] string? mobile = null,
            CancellationToken cancellationToken = default)
        {
            await EnsureApplicantOrStaffOwnershipAsync(applicationId, applicationNo, mobile, cancellationToken).ConfigureAwait(false);
            if (file == null || file.Length == 0 || file.Length > 2 * 1024 * 1024)
            {
                throw new ArgumentException("A valid file up to 2 MB is required.");
            }
            await using var stream = file.OpenReadStream();
            var id = await _service.UploadDocumentAsync(applicationId, documentType, file.FileName, file.ContentType ?? "application/octet-stream", stream, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
        }

        [AllowAnonymous]
        [HttpPost("applications/{applicationId:long}/payment")]
        public async Task<ActionResult<ApiEnvelope<int>>> RecordPayment(long applicationId, [FromBody] RecordApplicationPaymentRequest request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            await EnsureApplicantOrStaffOwnershipAsync(applicationId, request.ApplicationNo, request.Mobile, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<int>.Ok(await _service.RecordApplicationPaymentAsync(applicationId, request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));
        }

        [HttpPost("applications/{applicationId:long}/stage")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD)]
        public async Task<ActionResult<ApiEnvelope<AdmissionApplicationDto>>> TransitionStage(long applicationId, [FromBody] TransitionScrutinyStageRequest request, CancellationToken cancellationToken)
        {
            try
            {
                return Ok(ApiEnvelope<AdmissionApplicationDto>.Ok(await _service.TransitionStageAsync(applicationId, request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<AdmissionApplicationDto>.Fail("Admission Transition Conflict", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpPost("cycles/{cycleId:long}/merit-list")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD)]
        public async Task<ActionResult<ApiEnvelope<MeritGenerationResultDto>>> GenerateMeritList(long cycleId, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<MeritGenerationResultDto>.Ok(await _service.GenerateMeritListAsync(cycleId, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpGet("analytics")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD + "," + SecurityConstants.ACCOUNTANT)]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<AdmissionAnalyticsItemDto>>>> GetAnalytics([FromQuery] long? academicYearId, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<IReadOnlyList<AdmissionAnalyticsItemDto>>.Ok(await _service.GetAnalyticsSummaryAsync(academicYearId, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        private async Task EnsureApplicantOrStaffOwnershipAsync(long applicationId, string? applicationNo, string? mobile, CancellationToken cancellationToken)
        {
            var isStaff = User?.Identity?.IsAuthenticated == true
                && (User.IsInRole(SecurityConstants.SUPER_ADMIN)
                    || User.IsInRole(SecurityConstants.PRINCIPAL)
                    || User.IsInRole(SecurityConstants.REGISTRAR)
                    || User.IsInRole(SecurityConstants.ACCOUNTANT)
                    || User.HasClaim("cms_perm", "ADM.MANAGE"));
            if (isStaff)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(applicationNo) || string.IsNullOrWhiteSpace(mobile))
            {
                throw new UnauthorizedAccessException("Application number and registered mobile number are required.");
            }

            AdmissionApplicationDto tracked;
            try
            {
                tracked = await _service.TrackApplicationAsync(applicationNo, mobile, cancellationToken).ConfigureAwait(false);
            }
            catch (KeyNotFoundException)
            {
                throw new UnauthorizedAccessException("Application verification failed.");
            }

            if (tracked.ApplicationId != applicationId)
            {
                throw new UnauthorizedAccessException("Application verification does not match the requested application.");
            }
        }

        private async Task ValidateAsync<T>(T model, CancellationToken cancellationToken)
        {
            var validator = _serviceProvider.GetService<IValidator<T>>();
            if (validator != null)
            {
                await validator.ValidateAndThrowAsync(model, cancellationToken).ConfigureAwait(false);
            }
        }

        private string GetCorrelationId()
            => HttpContext.Items.TryGetValue(SecurityConstants.CorrelationIdHeader, out var v) ? v?.ToString() ?? HttpContext.TraceIdentifier : HttpContext.TraceIdentifier;
    }
}
