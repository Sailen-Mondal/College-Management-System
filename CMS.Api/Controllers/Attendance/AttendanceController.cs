// Author: Anushka
// Date: 2026-12-03
// Purpose: REST API controller for Module 07 Attendance (FR-ATT-01..06, Exam Eligibility v0.4 contract).

using CMS.Business.Attendance;
using CMS.Models.Attendance;
using CMS.Models.Common;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CMS.Api.Controllers.Attendance
{
    [ApiController]
    [Authorize]
    [Route("api/v1/attendance")]
    public sealed class AttendanceController : ControllerBase
    {
        private const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        private readonly IAttendanceService _service;
        private readonly IServiceProvider _serviceProvider;

        public AttendanceController(IAttendanceService service, IServiceProvider serviceProvider)
        {
            ArgumentNullException.ThrowIfNull(service);
            ArgumentNullException.ThrowIfNull(serviceProvider);
            _service = service;
            _serviceProvider = serviceProvider;
        }

        [HttpGet("roster")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD + "," + SecurityConstants.FACULTY + "," + SecurityConstants.EXAM_CONTROLLER)]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<StudentRosterItemDto>>>> ListRoster(
            [FromQuery] long academicYearId,
            [FromQuery] long sectionId,
            [FromQuery] string? labBatchCode,
            CancellationToken cancellationToken)
        {
            var items = await _service.ListRosterBySectionAsync(academicYearId, sectionId, labBatchCode, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<StudentRosterItemDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpGet("sessions")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD + "," + SecurityConstants.FACULTY + "," + SecurityConstants.EXAM_CONTROLLER)]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<AttendanceSessionSummaryDto>>>> ListSessions(
            [FromQuery] long? academicYearId,
            [FromQuery] long? sectionId,
            [FromQuery] long? courseId,
            [FromQuery] long? facultyId,
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate,
            CancellationToken cancellationToken)
        {
            var items = await _service.ListSessionsAsync(academicYearId, sectionId, courseId, facultyId, fromDate, toDate, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<AttendanceSessionSummaryDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpGet("sessions/{sessionId:long}")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD + "," + SecurityConstants.FACULTY + "," + SecurityConstants.EXAM_CONTROLLER)]
        public async Task<ActionResult<ApiEnvelope<AttendanceSessionDetailDto>>> GetSessionDetail(
            long sessionId,
            CancellationToken cancellationToken)
        {
            var detail = await _service.GetSessionDetailAsync(sessionId, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<AttendanceSessionDetailDto>.Ok(detail, GetCorrelationId()));
        }

        [HttpPost("capture")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD + "," + SecurityConstants.FACULTY)]
        public async Task<ActionResult<ApiEnvelope<CapturePeriodAttendanceResultDto>>> CaptureAttendance(
            [FromBody] CapturePeriodAttendanceRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                var result = await _service.CapturePeriodAttendanceAsync(request, cancellationToken).ConfigureAwait(false);
                return Ok(ApiEnvelope<CapturePeriodAttendanceResultDto>.Ok(result, GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<CapturePeriodAttendanceResultDto>.Fail("Edit Window Expired", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpGet("percentages")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD + "," + SecurityConstants.FACULTY + "," + SecurityConstants.EXAM_CONTROLLER + "," + SecurityConstants.STUDENT + "," + SecurityConstants.PARENT)]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<StudentSubjectAttendanceDto>>>> ListPercentages(
            [FromQuery] long? academicYearId,
            [FromQuery] long? sectionId,
            [FromQuery] long? courseId,
            [FromQuery] long? studentId,
            [FromQuery] decimal? belowPercent,
            CancellationToken cancellationToken)
        {
            var items = await _service.ListStudentPercentagesAsync(academicYearId, sectionId, courseId, studentId, belowPercent, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<StudentSubjectAttendanceDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpGet("shortage")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD + "," + SecurityConstants.FACULTY + "," + SecurityConstants.EXAM_CONTROLLER + "," + SecurityConstants.STUDENT + "," + SecurityConstants.PARENT)]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<StudentSubjectAttendanceDto>>>> ListShortage(
            [FromQuery] long? academicYearId,
            [FromQuery] long? sectionId,
            [FromQuery] long? courseId,
            [FromQuery] decimal thresholdPercent = AttendanceConstants.DefaultShortageThresholdPercent,
            CancellationToken cancellationToken = default)
        {
            var items = await _service.ListStudentPercentagesAsync(academicYearId, sectionId, courseId, null, thresholdPercent, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<StudentSubjectAttendanceDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpGet("daily-absentees")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD + "," + SecurityConstants.FACULTY + "," + SecurityConstants.EXAM_CONTROLLER)]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<DailyAbsenteeItemDto>>>> ListDailyAbsentees(
            [FromQuery] DateTime? attendanceDate,
            [FromQuery] long? academicYearId,
            [FromQuery] long? sectionId,
            [FromQuery] long? courseId,
            CancellationToken cancellationToken)
        {
            var effectiveDate = (attendanceDate ?? DateTime.UtcNow).Date;
            var items = await _service.ListDailyAbsenteesAsync(effectiveDate, academicYearId, sectionId, courseId, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<DailyAbsenteeItemDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpGet("monthly-register")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD + "," + SecurityConstants.FACULTY + "," + SecurityConstants.EXAM_CONTROLLER)]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<MonthlyRegisterEntryDto>>>> ListMonthlyRegister(
            [FromQuery] long academicYearId,
            [FromQuery] int yearNumber,
            [FromQuery] int monthNumber,
            [FromQuery] long? sectionId,
            [FromQuery] long? courseId,
            CancellationToken cancellationToken)
        {
            var items = await _service.ListMonthlyRegisterAsync(academicYearId, yearNumber, monthNumber, sectionId, courseId, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<MonthlyRegisterEntryDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpGet("monthly-register/export")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD + "," + SecurityConstants.FACULTY + "," + SecurityConstants.EXAM_CONTROLLER)]
        public async Task<IActionResult> ExportMonthlyRegister(
            [FromQuery] long academicYearId,
            [FromQuery] int yearNumber,
            [FromQuery] int monthNumber,
            [FromQuery] long? sectionId,
            [FromQuery] long? courseId,
            CancellationToken cancellationToken)
        {
            var bytes = await _service.ExportMonthlyRegisterExcelAsync(academicYearId, yearNumber, monthNumber, sectionId, courseId, cancellationToken).ConfigureAwait(false);
            return File(bytes, ExcelContentType, $"cms-attendance-register-{yearNumber}-{monthNumber:00}.xlsx");
        }

        [HttpGet("exam-eligibility")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD + "," + SecurityConstants.FACULTY + "," + SecurityConstants.EXAM_CONTROLLER + "," + SecurityConstants.STUDENT + "," + SecurityConstants.PARENT)]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<ExamAttendanceEligibilityDto>>>> GetExamEligibility(
            [FromQuery] long academicYearId,
            [FromQuery] int? semesterNumber,
            [FromQuery] long? sectionId,
            [FromQuery] long? studentId,
            CancellationToken cancellationToken)
        {
            var items = await _service.GetExamEligibilitySummaryAsync(academicYearId, semesterNumber, sectionId, studentId, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<ExamAttendanceEligibilityDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpGet("condonations")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD + "," + SecurityConstants.FACULTY + "," + SecurityConstants.EXAM_CONTROLLER + "," + SecurityConstants.STUDENT + "," + SecurityConstants.PARENT)]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<CondonationRequestDto>>>> ListCondonations(
            [FromQuery] long? academicYearId,
            [FromQuery] string? status,
            [FromQuery] long? studentId,
            CancellationToken cancellationToken)
        {
            var items = await _service.ListCondonationsAsync(academicYearId, status, studentId, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<CondonationRequestDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpPost("condonations")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD + "," + SecurityConstants.FACULTY + "," + SecurityConstants.STUDENT + "," + SecurityConstants.PARENT)]
        public async Task<ActionResult<ApiEnvelope<long>>> CreateCondonation(
            [FromBody] CreateCondonationRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            var id = await _service.CreateCondonationAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
        }

        [HttpPost("condonations/{condonationRequestId:long}/review")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD)]
        public async Task<ActionResult<ApiEnvelope<int>>> ReviewCondonation(
            long condonationRequestId,
            [FromBody] ReviewCondonationRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                var updated = await _service.ReviewCondonationAsync(condonationRequestId, request, cancellationToken).ConfigureAwait(false);
                return Ok(ApiEnvelope<int>.Ok(updated, GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<int>.Fail("Condonation Review Conflict", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpPost("biometric/import")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD)]
        public async Task<ActionResult<ApiEnvelope<BiometricImportResultDto>>> ImportBiometricPunches(
            [FromBody] BiometricBatchImportRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            var result = await _service.ImportBiometricPunchesAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<BiometricImportResultDto>.Ok(result, GetCorrelationId()));
        }

        [HttpPost("biometric/import-csv")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD)]
        public async Task<ActionResult<ApiEnvelope<BiometricImportResultDto>>> ImportBiometricCsv(
            IFormFile file,
            CancellationToken cancellationToken)
        {
            if (file == null || file.Length == 0 || file.Length > 2 * 1024 * 1024)
            {
                throw new ArgumentException("A non-empty CSV file up to 2 MB is required.");
            }

            await using var stream = file.OpenReadStream();
            var result = await _service.ImportBiometricCsvAsync(stream, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<BiometricImportResultDto>.Ok(result, GetCorrelationId()));
        }

        [HttpGet("biometric/logs")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD + "," + SecurityConstants.FACULTY + "," + SecurityConstants.EXAM_CONTROLLER)]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<BiometricPunchLogDto>>>> ListBiometricLogs(
            [FromQuery] string? employeeCode,
            [FromQuery] int maxRows = 100,
            CancellationToken cancellationToken = default)
        {
            var items = await _service.ListBiometricPunchesAsync(employeeCode, maxRows, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<BiometricPunchLogDto>>.Ok(items, GetCorrelationId()));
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
        {
            return HttpContext.Items.TryGetValue(SecurityConstants.CorrelationIdHeader, out var value)
                ? value?.ToString() ?? HttpContext.TraceIdentifier
                : HttpContext.TraceIdentifier;
        }
    }
}
