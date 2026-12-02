// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: Audit trail search controller exposing GET /api/v1/audit/logs for authorized audit viewers (FR-RPT-04).

using CMS.Business.Audit;
using CMS.Models.Audit;
using CMS.Models.Common;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CMS.Api.Controllers.Reports
{
    public sealed class AuditLogSearchRequestValidator : AbstractValidator<AuditLogSearchRequestDto>
    {
        public AuditLogSearchRequestValidator()
        {
            RuleFor(x => x.ModuleCode).MaximumLength(32);
            RuleFor(x => x.EntityName).MaximumLength(128);
            RuleFor(x => x.EntityId).MaximumLength(64);
            RuleFor(x => x.Action).MaximumLength(32);
            RuleFor(x => x.SearchTerm).MaximumLength(150);
            RuleFor(x => x.CorrelationId).MaximumLength(64);
            RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
            RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
            RuleFor(x => x.ToUtc)
                .GreaterThanOrEqualTo(x => x.FromUtc!.Value)
                .When(x => x.FromUtc.HasValue && x.ToUtc.HasValue)
                .WithMessage("ToUtc must be greater than or equal to FromUtc.");
        }
    }

    [ApiController]
    [Authorize(Policy = "RequireAuditViewer")]
    [Route("api/v1/audit")]
    public sealed class AuditLogsController : ControllerBase
    {
        private readonly IAuditQueryService _auditQueryService;
        private readonly IValidator<AuditLogSearchRequestDto> _validator;

        public AuditLogsController(
            IAuditQueryService auditQueryService,
            IValidator<AuditLogSearchRequestDto> validator)
        {
            ArgumentNullException.ThrowIfNull(auditQueryService);
            ArgumentNullException.ThrowIfNull(validator);

            _auditQueryService = auditQueryService;
            _validator = validator;
        }

        [HttpGet("logs")]
        public async Task<ActionResult<ApiEnvelope<PagedResult<AuditLogEntryDto>>>> Search(
            [FromQuery] AuditLogSearchRequestDto request,
            CancellationToken cancellationToken)
        {
            await _validator.ValidateAndThrowAsync(request, cancellationToken).ConfigureAwait(false);
            var results = await _auditQueryService.SearchAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<PagedResult<AuditLogEntryDto>>.Ok(results, GetCorrelationId()));
        }

        private string GetCorrelationId()
        {
            return HttpContext.Items.TryGetValue(SecurityConstants.CorrelationIdHeader, out var value)
                ? value?.ToString() ?? HttpContext.TraceIdentifier
                : HttpContext.TraceIdentifier;
        }
    }
}
