// Author: Anushka
// Date: 2026-12-02
// Purpose: REST API controller for Module 05 Faculty & Staff Management (FR-FAC-01..06) enforcing RBAC, ownership, and ApiEnvelope responses.

using CMS.Business.Faculty;
using CMS.Models.Common;
using CMS.Models.Faculty;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CMS.Api.Controllers.Faculty
{
    [ApiController]
    [Authorize]
    [Route("api/v1/faculty")]
    public sealed class FacultyController : ControllerBase
    {
        private const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        private readonly IFacultyService _service;
        private readonly IServiceProvider _serviceProvider;

        public FacultyController(IFacultyService service, IServiceProvider serviceProvider)
        {
            ArgumentNullException.ThrowIfNull(service);
            ArgumentNullException.ThrowIfNull(serviceProvider);

            _service = service;
            _serviceProvider = serviceProvider;
        }

        [HttpGet("directory")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<FacultyDirectoryItemDto>>>> ListDirectory(
            [FromQuery] long? departmentId,
            CancellationToken cancellationToken)
        {
            var items = await _service.ListDirectoryAsync(departmentId, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<FacultyDirectoryItemDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpGet("profiles")]
        [Authorize(Policy = "RequireFacultyStaffRead")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<FacultyProfileDto>>>> ListProfiles(
            [FromQuery] long? departmentId,
            [FromQuery] string? designation,
            [FromQuery] string? employmentStatus,
            [FromQuery] string? searchTerm,
            CancellationToken cancellationToken)
        {
            var items = await _service
                .ListProfilesAsync(departmentId, designation, employmentStatus, searchTerm, cancellationToken)
                .ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<FacultyProfileDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpGet("profiles/{facultyId:long}")]
        [Authorize(Policy = "RequireFacultyStaffRead")]
        public async Task<ActionResult<ApiEnvelope<FacultyProfileDto>>> GetProfile(
            long facultyId,
            CancellationToken cancellationToken)
        {
            var profile = await _service.GetProfileAsync(facultyId, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<FacultyProfileDto>.Ok(profile, GetCorrelationId()));
        }

        [HttpPost("profiles")]
        [Authorize(Policy = "RequireAdminStaff")]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertProfile(
            [FromBody] UpsertFacultyProfileRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                var id = await _service.UpsertProfileAsync(request, cancellationToken).ConfigureAwait(false);
                return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<long>.Fail("Faculty Profile Conflict", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpGet("allocations")]
        [Authorize(Policy = "RequireFacultyStaffRead")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<SubjectAllocationDto>>>> ListAllocations(
            [FromQuery] long? facultyId,
            [FromQuery] long? departmentId,
            [FromQuery] long? academicYearId,
            [FromQuery] int? semesterNumber,
            [FromQuery] long? sectionId,
            [FromQuery] bool? activeOnly,
            CancellationToken cancellationToken)
        {
            var items = await _service
                .ListSubjectAllocationsAsync(facultyId, departmentId, academicYearId, semesterNumber, sectionId, activeOnly, cancellationToken)
                .ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<SubjectAllocationDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpPost("allocations")]
        [Authorize(Policy = "RequireHodOrAdmin")]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertAllocation(
            [FromBody] UpsertSubjectAllocationRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                var id = await _service.UpsertSubjectAllocationAsync(request, cancellationToken).ConfigureAwait(false);
                return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<long>.Fail("Subject Allocation Conflict", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpPatch("allocations/{allocationId:long}/status")]
        [Authorize(Policy = "RequireHodOrAdmin")]
        public async Task<ActionResult<ApiEnvelope<int>>> UpdateAllocationStatus(
            long allocationId,
            [FromBody] UpdateAllocationStatusRequest request,
            CancellationToken cancellationToken)
        {
            var updated = await _service
                .UpdateSubjectAllocationStatusAsync(allocationId, request.IsActive, cancellationToken)
                .ConfigureAwait(false);
            return Ok(ApiEnvelope<int>.Ok(updated, GetCorrelationId()));
        }

        [HttpGet("leave-types")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<LeaveTypeDto>>>> ListLeaveTypes(
            [FromQuery] bool? activeOnly,
            CancellationToken cancellationToken)
        {
            var items = await _service.ListLeaveTypesAsync(activeOnly, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<LeaveTypeDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpPost("leave-types")]
        [Authorize(Policy = "RequireAdminStaff")]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertLeaveType(
            [FromBody] UpsertLeaveTypeRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                var id = await _service.UpsertLeaveTypeAsync(request, cancellationToken).ConfigureAwait(false);
                return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<long>.Fail("Leave Type Conflict", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpGet("leave-balances")]
        [Authorize(Policy = "RequireLeaveApplicant")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<LeaveBalanceDto>>>> ListLeaveBalances(
            [FromQuery] long? facultyId,
            [FromQuery] long? academicYearId,
            [FromQuery] long? departmentId,
            CancellationToken cancellationToken)
        {
            var items = await _service
                .ListLeaveBalancesAsync(facultyId, academicYearId, departmentId, cancellationToken)
                .ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<LeaveBalanceDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpPost("leave-balances")]
        [Authorize(Policy = "RequireAdminStaff")]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertLeaveBalance(
            [FromBody] UpsertLeaveBalanceRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                var id = await _service.UpsertLeaveBalanceAsync(request, cancellationToken).ConfigureAwait(false);
                return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<long>.Fail("Leave Balance Conflict", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpGet("leaves")]
        [Authorize(Policy = "RequireLeaveApplicant")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<FacultyLeaveRequestDto>>>> ListLeaveRequests(
            [FromQuery] long? facultyId,
            [FromQuery] long? departmentId,
            [FromQuery] long? academicYearId,
            [FromQuery] string? status,
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate,
            CancellationToken cancellationToken)
        {
            var items = await _service
                .ListLeaveRequestsAsync(facultyId, departmentId, academicYearId, status, fromDate, toDate, cancellationToken)
                .ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<FacultyLeaveRequestDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpPost("leaves")]
        [Authorize(Policy = "RequireLeaveApplicant")]
        public async Task<ActionResult<ApiEnvelope<long>>> ApplyLeave(
            [FromBody] ApplyFacultyLeaveRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                var id = await _service.ApplyLeaveAsync(request, cancellationToken).ConfigureAwait(false);
                return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<long>.Fail("Leave Application Conflict", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpPatch("leaves/{leaveRequestId:long}/review")]
        [Authorize(Policy = "RequireLeaveApprover")]
        public async Task<ActionResult<ApiEnvelope<int>>> ReviewLeave(
            long leaveRequestId,
            [FromBody] ReviewFacultyLeaveRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                var updated = await _service.ReviewLeaveAsync(leaveRequestId, request, cancellationToken).ConfigureAwait(false);
                return Ok(ApiEnvelope<int>.Ok(updated, GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<int>.Fail("Leave Review Conflict", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpPost("leaves/{leaveRequestId:long}/cancel")]
        [Authorize(Policy = "RequireLeaveApplicant")]
        public async Task<ActionResult<ApiEnvelope<int>>> CancelLeave(
            long leaveRequestId,
            [FromBody] ReviewFacultyLeaveRequest? request,
            CancellationToken cancellationToken)
        {
            var cancelRequest = new ReviewFacultyLeaveRequest
            {
                NewStatus = "Cancelled",
                ReviewerRemarks = request?.ReviewerRemarks
            };

            try
            {
                var updated = await _service.ReviewLeaveAsync(leaveRequestId, cancelRequest, cancellationToken).ConfigureAwait(false);
                return Ok(ApiEnvelope<int>.Ok(updated, GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<int>.Fail("Leave Cancellation Conflict", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpGet("workload")]
        [Authorize(Policy = "RequireLeaveApplicant")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<FacultyWorkloadItemDto>>>> GetWorkloadReport(
            [FromQuery] long? academicYearId,
            [FromQuery] long? departmentId,
            [FromQuery] int? semesterNumber,
            [FromQuery] long? facultyId,
            CancellationToken cancellationToken)
        {
            var items = await _service
                .GetWorkloadReportAsync(academicYearId, departmentId, semesterNumber, facultyId, cancellationToken)
                .ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<FacultyWorkloadItemDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpGet("payroll/summary")]
        [Authorize(Policy = "RequirePayrollAccess")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<FacultyPayrollMonthlyDto>>>> GetMonthlyPayrollSummary(
            [FromQuery] int year,
            [FromQuery] int month,
            [FromQuery] long? departmentId,
            CancellationToken cancellationToken)
        {
            var items = await _service
                .GetMonthlyPayrollSummaryAsync(year, month, departmentId, cancellationToken)
                .ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<FacultyPayrollMonthlyDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpGet("payroll/export")]
        [Authorize(Policy = "RequirePayrollAccess")]
        public async Task<IActionResult> ExportMonthlyPayroll(
            [FromQuery] int year,
            [FromQuery] int month,
            [FromQuery] long? departmentId,
            CancellationToken cancellationToken)
        {
            var bytes = await _service
                .ExportMonthlyPayrollExcelAsync(year, month, departmentId, cancellationToken)
                .ConfigureAwait(false);
            return File(bytes, ExcelContentType, $"cms-faculty-payroll-{year:0000}-{month:00}.xlsx");
        }

        [HttpPost("feedback")]
        [Authorize(Policy = "RequireStudentFeedbackSubmit")]
        public async Task<ActionResult<ApiEnvelope<long>>> SubmitFeedback(
            [FromBody] SubmitFacultyFeedbackRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                var id = await _service.SubmitFeedbackAsync(request, cancellationToken).ConfigureAwait(false);
                return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<long>.Fail("Feedback Submission Conflict", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpGet("feedback/summary")]
        [Authorize(Policy = "RequireFeedbackSummaryAccess")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<FacultyFeedbackSummaryDto>>>> GetFeedbackSummary(
            [FromQuery] long? facultyId,
            [FromQuery] long? departmentId,
            [FromQuery] long? academicYearId,
            [FromQuery] long? courseId,
            CancellationToken cancellationToken)
        {
            var items = await _service
                .GetFeedbackSummaryAsync(facultyId, departmentId, academicYearId, courseId, cancellationToken)
                .ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<FacultyFeedbackSummaryDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpGet("feedback/{facultyId:long}/comments")]
        [Authorize(Policy = "RequireFeedbackSummaryAccess")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<FacultyFeedbackCommentDto>>>> ListFeedbackComments(
            long facultyId,
            [FromQuery] long? courseId,
            [FromQuery] long? academicYearId,
            CancellationToken cancellationToken)
        {
            var items = await _service
                .ListFeedbackCommentsAsync(facultyId, courseId, academicYearId, cancellationToken)
                .ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<FacultyFeedbackCommentDto>>.Ok(items, GetCorrelationId()));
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
