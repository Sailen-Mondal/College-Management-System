// Author: Anushka
// Date: 2026-12-03
// Purpose: REST API controller for Module 08 Examinations and Results (FR-EXM-01..08).

using CMS.Business.Exams;
using CMS.Models.Common;
using CMS.Models.Exams;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CMS.Api.Controllers.Exams
{
    [ApiController]
    [Authorize]
    [Route("api/v1/exams")]
    public sealed class ExamsController : ControllerBase
    {
        private readonly IExamService _service;
        private readonly IServiceProvider _serviceProvider;

        public ExamsController(IExamService service, IServiceProvider serviceProvider)
        {
            ArgumentNullException.ThrowIfNull(service);
            ArgumentNullException.ThrowIfNull(serviceProvider);
            _service = service;
            _serviceProvider = serviceProvider;
        }

        [HttpGet("types")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.EXAM_CONTROLLER + "," + SecurityConstants.HOD + "," + SecurityConstants.FACULTY)]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<ExamTypeDto>>>> ListTypes(CancellationToken cancellationToken)
            => Ok(ApiEnvelope<IReadOnlyList<ExamTypeDto>>.Ok(await _service.ListTypesAsync(cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost("types")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.EXAM_CONTROLLER)]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertType([FromBody] UpsertExamTypeRequest request, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<long>.Ok(await _service.UpsertTypeAsync(request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpGet("cycles")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.EXAM_CONTROLLER + "," + SecurityConstants.HOD + "," + SecurityConstants.FACULTY + "," + SecurityConstants.STUDENT + "," + SecurityConstants.PARENT)]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<ExamCycleDto>>>> ListCycles([FromQuery] long? academicYearId, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<IReadOnlyList<ExamCycleDto>>.Ok(await _service.ListCyclesAsync(academicYearId, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost("cycles")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.EXAM_CONTROLLER)]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertCycle([FromBody] UpsertExamCycleRequest request, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<long>.Ok(await _service.UpsertCycleAsync(request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpGet("datesheets")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.EXAM_CONTROLLER + "," + SecurityConstants.HOD + "," + SecurityConstants.FACULTY + "," + SecurityConstants.STUDENT + "," + SecurityConstants.PARENT)]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<ExamDateSheetItemDto>>>> ListDateSheet([FromQuery] long? examCycleId, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<IReadOnlyList<ExamDateSheetItemDto>>.Ok(await _service.ListDateSheetAsync(examCycleId, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost("datesheets")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.EXAM_CONTROLLER)]
        public async Task<ActionResult<ApiEnvelope<UpsertDateSheetResultDto>>> UpsertDateSheet([FromBody] UpsertExamDateSheetRequest request, CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                return Ok(ApiEnvelope<UpsertDateSheetResultDto>.Ok(await _service.UpsertDateSheetAsync(request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<UpsertDateSheetResultDto>.Fail("Exam Clash Detected", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpGet("hall-tickets")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.EXAM_CONTROLLER + "," + SecurityConstants.HOD + "," + SecurityConstants.FACULTY + "," + SecurityConstants.STUDENT + "," + SecurityConstants.PARENT)]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<HallTicketDto>>>> ListHallTickets([FromQuery] long? examCycleId, [FromQuery] long? studentId, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<IReadOnlyList<HallTicketDto>>.Ok(await _service.ListHallTicketsAsync(examCycleId, studentId, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost("hall-tickets/evaluate")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.EXAM_CONTROLLER)]
        public async Task<ActionResult<ApiEnvelope<HallTicketDto>>> EvaluateHallTicket([FromBody] EvaluateHallTicketRequest request, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<HallTicketDto>.Ok(await _service.EvaluateAndIssueHallTicketAsync(request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpGet("hall-tickets/{examCycleId:long}/{studentId:long}/pdf")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.EXAM_CONTROLLER + "," + SecurityConstants.STUDENT + "," + SecurityConstants.PARENT)]
        public async Task<IActionResult> DownloadHallTicketPdf(long examCycleId, long studentId, CancellationToken cancellationToken)
        {
            try
            {
                var pdf = await _service.RenderHallTicketPdfAsync(examCycleId, studentId, cancellationToken).ConfigureAwait(false);
                return File(pdf, "application/pdf", $"cms-hall-ticket-{examCycleId}-{studentId}.pdf");
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<string>.Fail("Hall Ticket Withheld", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpGet("marks")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.EXAM_CONTROLLER + "," + SecurityConstants.HOD + "," + SecurityConstants.FACULTY)]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<ExamMarkDto>>>> ListMarks([FromQuery] long? examCycleId, [FromQuery] long? examTypeId, [FromQuery] long? courseId, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<IReadOnlyList<ExamMarkDto>>.Ok(await _service.ListMarksAsync(examCycleId, examTypeId, courseId, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost("marks")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.EXAM_CONTROLLER + "," + SecurityConstants.HOD + "," + SecurityConstants.FACULTY)]
        public async Task<ActionResult<ApiEnvelope<long>>> SaveMark([FromBody] SaveExamMarkRequest request, CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                return Ok(ApiEnvelope<long>.Ok(await _service.SaveMarkAsync(request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<long>.Fail("Marks Submission Conflict", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpPost("marks/import-excel")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.EXAM_CONTROLLER + "," + SecurityConstants.HOD + "," + SecurityConstants.FACULTY)]
        public async Task<ActionResult<ApiEnvelope<int>>> ImportMarksExcel([FromQuery] long examCycleId, [FromQuery] long examTypeId, [FromQuery] long courseId, IFormFile file, CancellationToken cancellationToken)
        {
            if (file == null || file.Length == 0 || file.Length > 2 * 1024 * 1024)
            {
                throw new ArgumentException("A valid Excel workbook up to 2 MB is required.");
            }
            await using var stream = file.OpenReadStream();
            return Ok(ApiEnvelope<int>.Ok(await _service.ImportMarksExcelAsync(examCycleId, examTypeId, courseId, stream, cancellationToken).ConfigureAwait(false), GetCorrelationId()));
        }

        [HttpPost("marks/lock")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.EXAM_CONTROLLER)]
        public async Task<ActionResult<ApiEnvelope<int>>> LockMarks([FromBody] LockExamMarksRequest request, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<int>.Ok(await _service.LockMarksAsync(request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost("marks/{markId:long}/moderate")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.EXAM_CONTROLLER)]
        public async Task<ActionResult<ApiEnvelope<int>>> ModerateMark(long markId, [FromBody] ModerateMarkRequest request, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<int>.Ok(await _service.ModerateMarkAsync(markId, request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost("cycles/{examCycleId:long}/process-results")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.EXAM_CONTROLLER)]
        public async Task<ActionResult<ApiEnvelope<int>>> ProcessResults(long examCycleId, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<int>.Ok(await _service.ProcessCycleResultsAsync(examCycleId, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost("cycles/{examCycleId:long}/publish-results")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.EXAM_CONTROLLER)]
        public async Task<ActionResult<ApiEnvelope<int>>> PublishResults(long examCycleId, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<int>.Ok(await _service.PublishCycleResultsAsync(examCycleId, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpGet("results")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.EXAM_CONTROLLER + "," + SecurityConstants.HOD + "," + SecurityConstants.FACULTY + "," + SecurityConstants.STUDENT + "," + SecurityConstants.PARENT)]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<StudentSemesterResultDto>>>> ListResults([FromQuery] long? examCycleId, [FromQuery] long? studentId, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<IReadOnlyList<StudentSemesterResultDto>>.Ok(await _service.ListResultsAsync(examCycleId, studentId, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpGet("results/{examCycleId:long}/{studentId:long}/pdf")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.EXAM_CONTROLLER + "," + SecurityConstants.STUDENT + "," + SecurityConstants.PARENT)]
        public async Task<IActionResult> DownloadGradeCardPdf(long examCycleId, long studentId, CancellationToken cancellationToken)
        {
            var pdf = await _service.RenderGradeCardPdfAsync(examCycleId, studentId, cancellationToken).ConfigureAwait(false);
            return File(pdf, "application/pdf", $"cms-gradecard-{examCycleId}-{studentId}.pdf");
        }

        [HttpGet("cycles/{examCycleId:long}/analytics")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.EXAM_CONTROLLER + "," + SecurityConstants.HOD)]
        public async Task<ActionResult<ApiEnvelope<ExamAnalyticsDto>>> GetAnalytics(long examCycleId, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<ExamAnalyticsDto>.Ok(await _service.GetResultAnalyticsAsync(examCycleId, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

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
