// Author: Anushka
// Date: 2026-12-02
// Purpose: REST API controller for Module 06 Timetable (FR-TT-01..04) enforcing RBAC, ownership, 409 clash responses, and PDF export.

using CMS.Business.Timetable;
using CMS.Models.Common;
using CMS.Models.Timetable;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CMS.Api.Controllers.Timetable
{
    [ApiController]
    [Authorize]
    [Route("api/v1/timetable")]
    public sealed class TimetableController : ControllerBase
    {
        private const string PdfContentType = "application/pdf";

        private readonly ITimetableService _service;
        private readonly IServiceProvider _serviceProvider;

        public TimetableController(ITimetableService service, IServiceProvider serviceProvider)
        {
            ArgumentNullException.ThrowIfNull(service);
            ArgumentNullException.ThrowIfNull(serviceProvider);

            _service = service;
            _serviceProvider = serviceProvider;
        }

        [HttpGet("periods")]
        [Authorize(Policy = "RequireTimetableRead")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<PeriodSlotDto>>>> ListPeriodSlots(
            [FromQuery] long? academicYearId,
            [FromQuery] bool? activeOnly,
            [FromQuery] bool includeBreaks = true,
            CancellationToken cancellationToken = default)
        {
            var items = await _service
                .ListPeriodSlotsAsync(academicYearId, activeOnly, includeBreaks, cancellationToken)
                .ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<PeriodSlotDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpPost("periods")]
        [Authorize(Policy = "RequireTimetableConfigManage")]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertPeriodSlot(
            [FromBody] UpsertPeriodSlotRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                var id = await _service.UpsertPeriodSlotAsync(request, cancellationToken).ConfigureAwait(false);
                return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<long>.Fail("Period Slot Conflict", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpGet("rooms")]
        [Authorize(Policy = "RequireTimetableRead")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<RoomDto>>>> ListRooms(
            [FromQuery] long? departmentId,
            [FromQuery] string? roomType,
            [FromQuery] bool? activeOnly,
            [FromQuery] string? searchTerm,
            CancellationToken cancellationToken)
        {
            var items = await _service
                .ListRoomsAsync(departmentId, roomType, activeOnly, searchTerm, cancellationToken)
                .ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<RoomDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpPost("rooms")]
        [Authorize(Policy = "RequireTimetableConfigManage")]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertRoom(
            [FromBody] UpsertRoomRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                var id = await _service.UpsertRoomAsync(request, cancellationToken).ConfigureAwait(false);
                return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<long>.Fail("Room Conflict", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpGet("entries")]
        [Authorize(Policy = "RequireTimetableRead")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<TimetableEntryDto>>>> ListEntries(
            [FromQuery] long? academicYearId,
            [FromQuery] int? semesterNumber,
            [FromQuery] long? sectionId,
            [FromQuery] long? facultyId,
            [FromQuery] long? roomId,
            [FromQuery] long? departmentId,
            [FromQuery] int? dayOfWeek,
            [FromQuery] string? electiveGroupCode,
            [FromQuery] bool? activeOnly = true,
            CancellationToken cancellationToken = default)
        {
            var items = await _service
                .ListEntriesAsync(academicYearId, semesterNumber, sectionId, facultyId, roomId, departmentId, dayOfWeek, electiveGroupCode, activeOnly, cancellationToken)
                .ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<TimetableEntryDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpGet("entries/{entryId:long}")]
        [Authorize(Policy = "RequireTimetableRead")]
        public async Task<ActionResult<ApiEnvelope<TimetableEntryDto>>> GetEntry(
            long entryId,
            CancellationToken cancellationToken)
        {
            var item = await _service.GetEntryByIdAsync(entryId, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<TimetableEntryDto>.Ok(item, GetCorrelationId()));
        }

        [HttpPost("entries/check-clashes")]
        [Authorize(Policy = "RequireTimetableScheduleManage")]
        public async Task<ActionResult<ApiEnvelope<TimetableClashCheckResultDto>>> CheckClashes(
            [FromBody] UpsertTimetableEntryRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                var result = await _service.CheckClashesAsync(request, cancellationToken).ConfigureAwait(false);
                return Ok(ApiEnvelope<TimetableClashCheckResultDto>.Ok(result, GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<TimetableClashCheckResultDto>.Fail("Timetable Clash Check Conflict", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpPost("entries")]
        [Authorize(Policy = "RequireTimetableScheduleManage")]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertEntry(
            [FromBody] UpsertTimetableEntryRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                var id = await _service.UpsertEntryAsync(request, cancellationToken).ConfigureAwait(false);
                return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
            }
            catch (TimetableClashException clashEx)
            {
                return Conflict(BuildClashEnvelope<long>("Timetable Schedule Clash", clashEx));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<long>.Fail("Timetable Entry Conflict", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpPatch("entries/{entryId:long}/status")]
        [Authorize(Policy = "RequireTimetableScheduleManage")]
        public async Task<ActionResult<ApiEnvelope<int>>> SetEntryStatus(
            long entryId,
            [FromBody] UpdateTimetableEntryStatusRequest request,
            CancellationToken cancellationToken)
        {
            try
            {
                var updated = await _service.SetEntryStatusAsync(entryId, request.IsActive, cancellationToken).ConfigureAwait(false);
                return Ok(ApiEnvelope<int>.Ok(updated, GetCorrelationId()));
            }
            catch (TimetableClashException clashEx)
            {
                return Conflict(BuildClashEnvelope<int>("Timetable Reactivation Clash", clashEx));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<int>.Fail("Timetable Status Conflict", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpGet("sections/{sectionId:long}")]
        [Authorize(Policy = "RequireTimetableRead")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<TimetableEntryDto>>>> GetSectionTimetable(
            long sectionId,
            [FromQuery] long? academicYearId,
            [FromQuery] int? semesterNumber,
            CancellationToken cancellationToken)
        {
            var items = await _service
                .GetSectionTimetableAsync(sectionId, academicYearId, semesterNumber, cancellationToken)
                .ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<TimetableEntryDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpGet("faculty/{facultyId:long}")]
        [Authorize(Policy = "RequireTimetableStaffRead")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<TimetableEntryDto>>>> GetFacultyTimetable(
            long facultyId,
            [FromQuery] long? academicYearId,
            [FromQuery] int? semesterNumber,
            CancellationToken cancellationToken)
        {
            var items = await _service
                .GetFacultyTimetableAsync(facultyId, academicYearId, semesterNumber, cancellationToken)
                .ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<TimetableEntryDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpGet("rooms/{roomId:long}")]
        [Authorize(Policy = "RequireTimetableRead")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<TimetableEntryDto>>>> GetRoomTimetable(
            long roomId,
            [FromQuery] long? academicYearId,
            [FromQuery] int? semesterNumber,
            CancellationToken cancellationToken)
        {
            var items = await _service
                .GetRoomTimetableAsync(roomId, academicYearId, semesterNumber, cancellationToken)
                .ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<TimetableEntryDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpGet("export/pdf")]
        [Authorize(Policy = "RequireTimetableRead")]
        public async Task<IActionResult> ExportPdf(
            [FromQuery] string viewType,
            [FromQuery] long targetId,
            [FromQuery] long? academicYearId,
            [FromQuery] int? semesterNumber,
            CancellationToken cancellationToken)
        {
            var bytes = await _service
                .ExportTimetablePdfAsync(viewType, targetId, academicYearId, semesterNumber, cancellationToken)
                .ConfigureAwait(false);
            var safeView = string.IsNullOrWhiteSpace(viewType) ? "section" : viewType.Trim().ToLowerInvariant();
            return File(bytes, PdfContentType, $"cms-timetable-{safeView}-{targetId}.pdf");
        }

        [HttpGet("substitutes")]
        [Authorize(Policy = "RequireTimetableSubstituteRead")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<TimetableSubstituteDto>>>> ListSubstitutes(
            [FromQuery] long? academicYearId,
            [FromQuery] long? departmentId,
            [FromQuery] long? originalFacultyId,
            [FromQuery] long? substituteFacultyId,
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate,
            [FromQuery] string? status,
            CancellationToken cancellationToken)
        {
            var items = await _service
                .ListSubstitutesAsync(academicYearId, departmentId, originalFacultyId, substituteFacultyId, fromDate, toDate, status, cancellationToken)
                .ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<TimetableSubstituteDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpGet("substitutes/available")]
        [Authorize(Policy = "RequireTimetableScheduleManage")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<AvailableSubstituteDto>>>> ListAvailableSubstitutes(
            [FromQuery] long timetableEntryId,
            [FromQuery] DateTime substitutionDate,
            CancellationToken cancellationToken)
        {
            var items = await _service
                .ListAvailableSubstitutesAsync(timetableEntryId, substitutionDate, cancellationToken)
                .ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<AvailableSubstituteDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpPost("substitutes")]
        [Authorize(Policy = "RequireTimetableScheduleManage")]
        public async Task<ActionResult<ApiEnvelope<long>>> AssignSubstitute(
            [FromBody] AssignSubstituteRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                var id = await _service.AssignSubstituteAsync(request, cancellationToken).ConfigureAwait(false);
                return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
            }
            catch (TimetableClashException clashEx)
            {
                return Conflict(BuildClashEnvelope<long>("Substitute Slot Clash", clashEx));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<long>.Fail("Substitute Assignment Conflict", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpPatch("substitutes/{substituteAssignmentId:long}/status")]
        [Authorize(Policy = "RequireTimetableSubstituteRead")]
        public async Task<ActionResult<ApiEnvelope<int>>> UpdateSubstituteStatus(
            long substituteAssignmentId,
            [FromBody] UpdateSubstituteStatusRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                var updated = await _service.UpdateSubstituteStatusAsync(substituteAssignmentId, request, cancellationToken).ConfigureAwait(false);
                return Ok(ApiEnvelope<int>.Ok(updated, GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<int>.Fail("Substitute Status Conflict", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        private ApiEnvelope<T> BuildClashEnvelope<T>(string title, TimetableClashException clashEx)
        {
            var errors = clashEx.Clashes
                .GroupBy(c => c.ClashType, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(c => c.Description).Distinct().ToArray(),
                    StringComparer.OrdinalIgnoreCase);

            var problem = new ProblemDetailsDto
            {
                Type = "https://httpstatuses.com/409",
                Title = title,
                Status = StatusCodes.Status409Conflict,
                Detail = clashEx.Message,
                Instance = HttpContext.Request.Path.Value,
                Errors = errors
            };

            return ApiEnvelope<T>.Fail(problem, GetCorrelationId());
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
