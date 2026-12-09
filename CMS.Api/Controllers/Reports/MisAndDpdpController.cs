// Author: Anushka
// Date: 2026-12-03
// Purpose: REST API controller for Module 14 MIS KPIs, NAAC Regulatory Reports, and DPDP Compliance (FR-RPT-01..03, NFR-05).

using CMS.Business.Reports;
using CMS.Models.Common;
using CMS.Models.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CMS.Api.Controllers.Reports
{
    [ApiController]
    [Authorize]
    [Route("api/v1/reports")]
    public sealed class MisAndDpdpController : ControllerBase
    {
        private readonly IMisAndDpdpService _service;

        public MisAndDpdpController(IMisAndDpdpService service)
        {
            ArgumentNullException.ThrowIfNull(service);
            _service = service;
        }

        [HttpGet("kpis")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD + "," + SecurityConstants.EXAM_CONTROLLER + "," + SecurityConstants.ACCOUNTANT)]
        public async Task<ActionResult<ApiEnvelope<ExecutiveKpiSummaryDto>>> GetKpis(CancellationToken cancellationToken)
            => Ok(ApiEnvelope<ExecutiveKpiSummaryDto>.Ok(await _service.GetKpiSummaryAsync(cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpGet("naac")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD + "," + SecurityConstants.EXAM_CONTROLLER + "," + SecurityConstants.ACCOUNTANT)]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<NaacProgramProfileDto>>>> GetNaac(CancellationToken cancellationToken)
            => Ok(ApiEnvelope<IReadOnlyList<NaacProgramProfileDto>>.Ok(await _service.GetNaacProfileAsync(cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpGet("naac/export-excel")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD + "," + SecurityConstants.EXAM_CONTROLLER + "," + SecurityConstants.ACCOUNTANT)]
        public async Task<IActionResult> ExportNaacExcel(CancellationToken cancellationToken)
            => File(await _service.ExportNaacExcelAsync(cancellationToken).ConfigureAwait(false), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "cms-naac-summary.xlsx");

        [HttpGet("naac/export-pdf")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD + "," + SecurityConstants.EXAM_CONTROLLER + "," + SecurityConstants.ACCOUNTANT)]
        public async Task<IActionResult> ExportNaacPdf(CancellationToken cancellationToken)
            => File(await _service.ExportNaacPdfAsync(cancellationToken).ConfigureAwait(false), "application/pdf", "cms-naac-summary.pdf");

        [HttpGet("dpdp/consents")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD + "," + SecurityConstants.EXAM_CONTROLLER + "," + SecurityConstants.ACCOUNTANT)]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<DpdpConsentRecordDto>>>> ListConsents([FromQuery] long? studentId, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<IReadOnlyList<DpdpConsentRecordDto>>.Ok(await _service.ListConsentsAsync(studentId, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost("dpdp/consents")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.STUDENT + "," + SecurityConstants.PARENT)]
        public async Task<ActionResult<ApiEnvelope<long>>> RecordConsent([FromBody] RecordDpdpConsentRequest request, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<long>.Ok(await _service.RecordConsentAsync(request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpGet("dpdp/erasures")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR)]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<DpdpErasureRequestDto>>>> ListErasures(CancellationToken cancellationToken)
            => Ok(ApiEnvelope<IReadOnlyList<DpdpErasureRequestDto>>.Ok(await _service.ListErasuresAsync(cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost("dpdp/erasure")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR)]
        public async Task<ActionResult<ApiEnvelope<long>>> ExecuteErasure([FromBody] ExecuteDpdpErasureRequest request, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<long>.Ok(await _service.ExecuteDpdpErasureAsync(request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        private string GetCorrelationId()
            => HttpContext.Items.TryGetValue(SecurityConstants.CorrelationIdHeader, out var v) ? v?.ToString() ?? HttpContext.TraceIdentifier : HttpContext.TraceIdentifier;
    }
}
