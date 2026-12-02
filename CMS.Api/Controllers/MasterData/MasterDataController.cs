// Author: Anushka
// Date: 2026-12-02
// Purpose: REST API controller for Module 02 Master Data & Configuration (FR-MST-01..05, CR #2).

using CMS.Business.MasterData;
using CMS.Models.Common;
using CMS.Models.MasterData;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CMS.Api.Controllers.MasterData
{
    [ApiController]
    [Authorize]
    [Route("api/v1/master-data")]
    public sealed class MasterDataController : ControllerBase
    {
        private const int MaxImportFileBytes = 2 * 1024 * 1024;
        private const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        private readonly IMasterDataService _service;
        private readonly IMasterBulkImportService _bulkImportService;
        private readonly IServiceProvider _serviceProvider;

        public MasterDataController(
            IMasterDataService service,
            IMasterBulkImportService bulkImportService,
            IServiceProvider serviceProvider)
        {
            ArgumentNullException.ThrowIfNull(service);
            ArgumentNullException.ThrowIfNull(bulkImportService);
            ArgumentNullException.ThrowIfNull(serviceProvider);

            _service = service;
            _bulkImportService = bulkImportService;
            _serviceProvider = serviceProvider;
        }

        [HttpGet("institution")]
        public async Task<ActionResult<ApiEnvelope<InstitutionProfileDto?>>> GetInstitutionProfile(CancellationToken cancellationToken)
        {
            var profile = await _service.GetInstitutionProfileAsync(cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<InstitutionProfileDto?>.Ok(profile, GetCorrelationId()));
        }

        [HttpPut("institution")]
        [Authorize(Policy = "RequireAdminStaff")]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertInstitutionProfile(
            [FromBody] UpsertInstitutionProfileRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            var id = await _service.UpsertInstitutionProfileAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
        }

        [HttpGet("academic-years")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<AcademicYearDto>>>> ListAcademicYears(
            [FromQuery] string? lifecycleState,
            CancellationToken cancellationToken)
        {
            var items = await _service.ListAcademicYearsAsync(lifecycleState, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<AcademicYearDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpPost("academic-years")]
        [Authorize(Policy = "RequireAdminStaff")]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertAcademicYear(
            [FromBody] UpsertAcademicYearRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            var id = await _service.UpsertAcademicYearAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
        }

        [HttpPatch("academic-years/{id:long}/state")]
        [Authorize(Policy = "RequireAdminStaff")]
        public async Task<ActionResult<ApiEnvelope<int>>> TransitionAcademicYearState(
            long id,
            [FromBody] UpdateAcademicYearStateRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                var updated = await _service.TransitionAcademicYearStateAsync(id, request, cancellationToken).ConfigureAwait(false);
                return Ok(ApiEnvelope<int>.Ok(updated, GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<int>.Fail("Lifecycle Transition Conflict", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpGet("academic-years/{yearId:long}/semesters")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<SemesterDto>>>> ListSemesters(
            long yearId,
            CancellationToken cancellationToken)
        {
            var items = await _service.ListSemestersByYearAsync(yearId, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<SemesterDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpPost("semesters")]
        [Authorize(Policy = "RequireAdminStaff")]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertSemester(
            [FromBody] UpsertSemesterRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            var id = await _service.UpsertSemesterAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
        }

        [HttpGet("departments")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<DepartmentDto>>>> ListDepartments(
            [FromQuery] bool? activeOnly,
            [FromQuery] string? searchTerm,
            CancellationToken cancellationToken)
        {
            var items = await _service.ListDepartmentsAsync(activeOnly, searchTerm, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<DepartmentDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpPost("departments")]
        [Authorize(Policy = "RequireAdminStaff")]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertDepartment(
            [FromBody] UpsertDepartmentRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            var id = await _service.UpsertDepartmentAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
        }

        [HttpGet("programs")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<ProgramDto>>>> ListPrograms(
            [FromQuery] long? departmentId,
            [FromQuery] string? degreeLevel,
            [FromQuery] bool? activeOnly,
            [FromQuery] string? searchTerm,
            CancellationToken cancellationToken)
        {
            var items = await _service.ListProgramsAsync(departmentId, degreeLevel, activeOnly, searchTerm, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<ProgramDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpPost("programs")]
        [Authorize(Policy = "RequireAdminStaff")]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertProgram(
            [FromBody] UpsertProgramRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            var id = await _service.UpsertProgramAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
        }

        [HttpGet("courses")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<CourseDto>>>> ListCourses(
            [FromQuery] long? departmentId,
            [FromQuery] long? programId,
            [FromQuery] int? semesterNumber,
            [FromQuery] bool? activeOnly,
            [FromQuery] string? searchTerm,
            CancellationToken cancellationToken)
        {
            var items = await _service.ListCoursesAsync(departmentId, programId, semesterNumber, activeOnly, searchTerm, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<CourseDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpPost("courses")]
        [Authorize(Policy = "RequireAdminStaff")]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertCourse(
            [FromBody] UpsertCourseRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            var id = await _service.UpsertCourseAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
        }

        [HttpGet("sections")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<SectionDto>>>> ListSections(
            [FromQuery] long? programId,
            [FromQuery] long? academicYearId,
            [FromQuery] int? semesterNumber,
            [FromQuery] bool? activeOnly,
            CancellationToken cancellationToken)
        {
            var items = await _service.ListSectionsAsync(programId, academicYearId, semesterNumber, activeOnly, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<SectionDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpPost("sections")]
        [Authorize(Policy = "RequireAdminStaff")]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertSection(
            [FromBody] UpsertSectionRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            var id = await _service.UpsertSectionAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
        }

        [HttpGet("regulations")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<RegulationDto>>>> ListRegulations(
            [FromQuery] long? programId,
            [FromQuery] bool? activeOnly,
            CancellationToken cancellationToken)
        {
            var items = await _service.ListRegulationsAsync(programId, activeOnly, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<RegulationDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpPost("regulations")]
        [Authorize(Policy = "RequireAdminStaff")]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertRegulation(
            [FromBody] UpsertRegulationRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            var id = await _service.UpsertRegulationAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
        }

        [HttpGet("regulations/{regulationId:long}/grading")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<GradingSchemeEntryDto>>>> ListGradingScheme(
            long regulationId,
            CancellationToken cancellationToken)
        {
            var items = await _service.ListGradingSchemeByRegulationAsync(regulationId, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<GradingSchemeEntryDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpPost("grading-schemes")]
        [Authorize(Policy = "RequireAdminStaff")]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertGradingSchemeEntry(
            [FromBody] UpsertGradingSchemeEntryRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                var id = await _service.UpsertGradingSchemeEntryAsync(request, cancellationToken).ConfigureAwait(false);
                return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<long>.Fail("Grading Band Overlap", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpGet("fee-heads")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<FeeHeadDto>>>> ListFeeHeads(
            [FromQuery] string? category,
            [FromQuery] bool? activeOnly,
            CancellationToken cancellationToken)
        {
            var items = await _service.ListFeeHeadsAsync(category, activeOnly, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<FeeHeadDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpPost("fee-heads")]
        [Authorize(Policy = "RequireAdminStaff")]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertFeeHead(
            [FromBody] UpsertFeeHeadRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            var id = await _service.UpsertFeeHeadAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
        }

        [HttpGet("holidays")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<HolidayDto>>>> ListHolidays(
            [FromQuery] long? academicYearId,
            [FromQuery] bool? activeOnly,
            CancellationToken cancellationToken)
        {
            var items = await _service.ListHolidaysAsync(academicYearId, activeOnly, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<HolidayDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpPost("holidays")]
        [Authorize(Policy = "RequireAdminStaff")]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertHoliday(
            [FromBody] UpsertHolidayRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            var id = await _service.UpsertHolidayAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
        }

        [HttpGet("import/template/{entityType}")]
        [Authorize(Policy = "RequireAdminStaff")]
        public IActionResult DownloadImportTemplate(string entityType)
        {
            var bytes = _bulkImportService.GenerateTemplate(entityType);
            return File(bytes, ExcelContentType, $"cms-{entityType.Trim().ToLowerInvariant()}-template.xlsx");
        }

        [HttpPost("import/{entityType}")]
        [Authorize(Policy = "RequireAdminStaff")]
        public async Task<ActionResult<ApiEnvelope<MasterBulkImportResultDto>>> BulkImport(
            string entityType,
            IFormFile file,
            CancellationToken cancellationToken)
        {
            if (file == null || file.Length == 0)
            {
                throw new ArgumentException("An .xlsx file must be uploaded.");
            }

            if (file.Length > MaxImportFileBytes)
            {
                throw new ArgumentException("Import workbook must not exceed 2 MB.");
            }

            await using var stream = file.OpenReadStream();
            var result = await _bulkImportService.ImportAsync(entityType, stream, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<MasterBulkImportResultDto>.Ok(result, GetCorrelationId()));
        }

        [HttpGet("export/{entityType}")]
        public async Task<IActionResult> ExportExcel(string entityType, CancellationToken cancellationToken)
        {
            var bytes = await _bulkImportService.ExportAsync(entityType, cancellationToken).ConfigureAwait(false);
            return File(bytes, ExcelContentType, $"cms-{entityType.Trim().ToLowerInvariant()}-export.xlsx");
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
