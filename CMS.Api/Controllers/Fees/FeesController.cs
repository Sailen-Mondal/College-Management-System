// Author: Anushka
// Date: 2026-12-03
// Purpose: REST API controller for Module 09 Fees & Finance (structures, demands, counter receipts, HMAC webhooks, cheques, Tally XML).

using System.Text;
using System.Text.Json;
using CMS.Business.Fees;
using CMS.Models.Common;
using CMS.Models.Fees;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CMS.Api.Controllers.Fees
{
    [ApiController]
    [Authorize]
    [Route("api/v1/fees")]
    public sealed class FeesController : ControllerBase
    {
        private readonly IFeeService _service;
        private readonly IServiceProvider _serviceProvider;

        public FeesController(IFeeService service, IServiceProvider serviceProvider)
        {
            ArgumentNullException.ThrowIfNull(service);
            ArgumentNullException.ThrowIfNull(serviceProvider);
            _service = service;
            _serviceProvider = serviceProvider;
        }

        [HttpGet("structures")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.ACCOUNTANT + "," + SecurityConstants.STUDENT + "," + SecurityConstants.PARENT)]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<FeeStructureDto>>>> ListStructures([FromQuery] long? academicYearId, [FromQuery] long? programId, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<IReadOnlyList<FeeStructureDto>>.Ok(await _service.ListStructuresAsync(academicYearId, programId, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost("structures")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.ACCOUNTANT)]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertStructure([FromBody] UpsertFeeStructureRequest request, CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<long>.Ok(await _service.UpsertStructureAsync(request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));
        }

        [HttpGet("demands")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.ACCOUNTANT + "," + SecurityConstants.STUDENT + "," + SecurityConstants.PARENT)]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<StudentFeeDemandDto>>>> ListDemands([FromQuery] long? academicYearId, [FromQuery] long? studentId, [FromQuery] string? demandStatus, [FromQuery] bool overdueOnly = false, CancellationToken cancellationToken = default)
            => Ok(ApiEnvelope<IReadOnlyList<StudentFeeDemandDto>>.Ok(await _service.ListDemandsAsync(academicYearId, studentId, demandStatus, overdueOnly, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost("demands/generate")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.ACCOUNTANT)]
        public async Task<ActionResult<ApiEnvelope<int>>> GenerateDemands([FromBody] GenerateTermDemandsRequest request, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<int>.Ok(await _service.GenerateTermDemandsAsync(request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpGet("eligibility/{studentId:long}")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.ACCOUNTANT + "," + SecurityConstants.EXAM_CONTROLLER + "," + SecurityConstants.STUDENT + "," + SecurityConstants.PARENT)]
        public async Task<ActionResult<ApiEnvelope<FeeDuesEligibilityResult>>> GetEligibility(long studentId, [FromQuery] long? academicYearId, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<FeeDuesEligibilityResult>.Ok(await _service.CheckStudentEligibilityAsync(studentId, academicYearId, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpGet("concessions")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.ACCOUNTANT + "," + SecurityConstants.STUDENT + "," + SecurityConstants.PARENT)]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<FeeConcessionDto>>>> ListConcessions([FromQuery] long? studentId, [FromQuery] string? status, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<IReadOnlyList<FeeConcessionDto>>.Ok(await _service.ListConcessionsAsync(studentId, status, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost("concessions")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.ACCOUNTANT)]
        public async Task<ActionResult<ApiEnvelope<long>>> CreateConcession([FromBody] CreateConcessionRequest request, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<long>.Ok(await _service.CreateConcessionAsync(request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost("concessions/{concessionId:long}/review")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR)]
        public async Task<ActionResult<ApiEnvelope<int>>> ReviewConcession(long concessionId, [FromBody] ReviewConcessionRequest request, CancellationToken cancellationToken)
        {
            try
            {
                return Ok(ApiEnvelope<int>.Ok(await _service.ReviewConcessionAsync(concessionId, request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<int>.Fail("Concession Review Conflict", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpGet("payments")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.ACCOUNTANT + "," + SecurityConstants.STUDENT + "," + SecurityConstants.PARENT)]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<FeePaymentDto>>>> ListPayments([FromQuery] long? studentId, [FromQuery] string? clearanceStatus, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<IReadOnlyList<FeePaymentDto>>.Ok(await _service.ListPaymentsAsync(studentId, clearanceStatus, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost("payments")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.ACCOUNTANT + "," + SecurityConstants.STUDENT + "," + SecurityConstants.PARENT)]
        public async Task<ActionResult<ApiEnvelope<RecordFeePaymentResultDto>>> RecordPayment([FromBody] RecordFeePaymentRequest request, CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                return Ok(ApiEnvelope<RecordFeePaymentResultDto>.Ok(await _service.RecordPaymentAsync(request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<RecordFeePaymentResultDto>.Fail("Payment Conflict", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpPost("payments/{paymentId:long}/cheque-status")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.ACCOUNTANT)]
        public async Task<ActionResult<ApiEnvelope<int>>> UpdateChequeStatus(long paymentId, [FromBody] UpdateChequeStatusRequest request, CancellationToken cancellationToken)
        {
            try
            {
                return Ok(ApiEnvelope<int>.Ok(await _service.UpdateChequeStatusAsync(paymentId, request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<int>.Fail("Cheque Status Conflict", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpGet("payments/{paymentId:long}/receipt")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.ACCOUNTANT + "," + SecurityConstants.STUDENT + "," + SecurityConstants.PARENT)]
        public async Task<IActionResult> DownloadReceiptPdf(long paymentId, CancellationToken cancellationToken)
        {
            var pdf = await _service.RenderReceiptPdfAsync(paymentId, cancellationToken).ConfigureAwait(false);
            return File(pdf, "application/pdf", $"cms-fee-receipt-{paymentId}.pdf");
        }

        [AllowAnonymous]
        [HttpPost("webhook/razorpay")]
        public async Task<ActionResult<ApiEnvelope<WebhookProcessResultDto>>> HandleRazorpayWebhook(CancellationToken cancellationToken)
        {
            using var reader = new StreamReader(Request.Body, Encoding.UTF8);
            var rawBody = await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
            var sig = Request.Headers["X-Razorpay-Signature"].FirstOrDefault() ?? string.Empty;
            var payload = JsonSerializer.Deserialize<PaymentWebhookPayload>(rawBody, new JsonSerializerOptions(JsonSerializerDefaults.Web))
                ?? throw new ArgumentException("Invalid webhook JSON payload.");

            try
            {
                var res = await _service.ProcessVerifiedWebhookAsync(rawBody, sig, payload, cancellationToken).ConfigureAwait(false);
                return Ok(ApiEnvelope<WebhookProcessResultDto>.Ok(res, GetCorrelationId()));
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(ApiEnvelope<WebhookProcessResultDto>.Fail("Invalid Signature", StatusCodes.Status401Unauthorized, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpPost("demands/send-reminders")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.ACCOUNTANT)]
        public async Task<ActionResult<ApiEnvelope<int>>> SendDueReminders([FromQuery] long? academicYearId, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<int>.Ok(await _service.SendDueRemindersAsync(academicYearId, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpGet("refunds")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.ACCOUNTANT + "," + SecurityConstants.STUDENT + "," + SecurityConstants.PARENT)]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<FeeRefundDto>>>> ListRefunds([FromQuery] long? studentId, [FromQuery] string? status, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<IReadOnlyList<FeeRefundDto>>.Ok(await _service.ListRefundsAsync(studentId, status, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost("refunds")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.ACCOUNTANT)]
        public async Task<ActionResult<ApiEnvelope<long>>> CreateRefund([FromBody] CreateRefundRequest request, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<long>.Ok(await _service.CreateRefundAsync(request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost("refunds/{refundId:long}/review")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR)]
        public async Task<ActionResult<ApiEnvelope<long>>> ReviewRefund(long refundId, [FromBody] ReviewConcessionRequest request, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<long>.Ok(await _service.ReviewRefundAsync(refundId, request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpGet("export/outstanding")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.ACCOUNTANT)]
        public async Task<IActionResult> ExportOutstanding([FromQuery] long? academicYearId, CancellationToken cancellationToken)
        {
            var bytes = await _service.ExportOutstandingExcelAsync(academicYearId, cancellationToken).ConfigureAwait(false);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "cms-fees-outstanding.xlsx");
        }

        [HttpGet("export/tally-xml")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.ACCOUNTANT)]
        public async Task<IActionResult> ExportTallyXml([FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate, CancellationToken cancellationToken)
        {
            var xml = await _service.ExportTallyXmlAsync(fromDate, toDate, cancellationToken).ConfigureAwait(false);
            return File(Encoding.UTF8.GetBytes(xml), "application/xml", "cms-tally-vouchers.xml");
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
