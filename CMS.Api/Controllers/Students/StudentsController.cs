// Author: Anushka
// Date: 2026-12-03
// Purpose: REST API controller for Module 04 Student Information System (FR-STU-01..06).

using CMS.Business.Students;
using CMS.Models.Common;
using CMS.Models.Students;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CMS.Api.Controllers.Students
{
    [ApiController]
    [Authorize]
    [Route("api/v1/students")]
    public sealed class StudentsController : ControllerBase
    {
        private readonly IStudentService _service;
        private readonly IServiceProvider _serviceProvider;

        public StudentsController(IStudentService service, IServiceProvider serviceProvider)
        {
            ArgumentNullException.ThrowIfNull(service);
            ArgumentNullException.ThrowIfNull(serviceProvider);
            _service = service;
            _serviceProvider = serviceProvider;
        }

        [HttpGet]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD + "," + SecurityConstants.FACULTY + "," + SecurityConstants.EXAM_CONTROLLER + "," + SecurityConstants.ACCOUNTANT + "," + SecurityConstants.LIBRARIAN + "," + SecurityConstants.WARDEN)]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<StudentProfileDto>>>> ListStudents(
            [FromQuery] string? searchTerm,
            [FromQuery] long? programId,
            [FromQuery] long? academicYearId,
            [FromQuery] long? sectionId,
            [FromQuery] int? semesterNumber,
            [FromQuery] string? status,
            CancellationToken cancellationToken)
        {
            var items = await _service.ListStudentsAsync(searchTerm, programId, academicYearId, sectionId, semesterNumber, status, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<StudentProfileDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpGet("{studentId:long}")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD + "," + SecurityConstants.FACULTY + "," + SecurityConstants.EXAM_CONTROLLER + "," + SecurityConstants.ACCOUNTANT + "," + SecurityConstants.LIBRARIAN + "," + SecurityConstants.WARDEN + "," + SecurityConstants.STUDENT + "," + SecurityConstants.PARENT)]
        public async Task<ActionResult<ApiEnvelope<StudentProfileDto>>> GetStudent(long studentId, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<StudentProfileDto>.Ok(await _service.GetStudentByIdAsync(studentId, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpGet("{studentId:long}/360")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD + "," + SecurityConstants.FACULTY + "," + SecurityConstants.EXAM_CONTROLLER + "," + SecurityConstants.ACCOUNTANT + "," + SecurityConstants.LIBRARIAN + "," + SecurityConstants.WARDEN + "," + SecurityConstants.STUDENT + "," + SecurityConstants.PARENT)]
        public async Task<ActionResult<ApiEnvelope<Student360Dto>>> GetStudent360(long studentId, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<Student360Dto>.Ok(await _service.GetStudent360Async(studentId, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR)]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertStudent([FromBody] UpsertStudentRequest request, CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<long>.Ok(await _service.UpsertStudentAsync(request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));
        }

        [HttpPost("promote")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR)]
        public async Task<ActionResult<ApiEnvelope<int>>> BulkPromote([FromBody] BulkPromoteStudentsRequest request, CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<int>.Ok(await _service.BulkPromoteAsync(request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));
        }

        [HttpPatch("{studentId:long}/status")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR)]
        public async Task<ActionResult<ApiEnvelope<int>>> UpdateStatus(long studentId, [FromBody] UpdateStudentStatusRequest request, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<int>.Ok(await _service.UpdateStatusAsync(studentId, request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpGet("certificates")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD + "," + SecurityConstants.FACULTY + "," + SecurityConstants.EXAM_CONTROLLER + "," + SecurityConstants.ACCOUNTANT + "," + SecurityConstants.LIBRARIAN + "," + SecurityConstants.WARDEN + "," + SecurityConstants.STUDENT + "," + SecurityConstants.PARENT)]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<CertificateRecordDto>>>> ListCertificates([FromQuery] long? studentId, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<IReadOnlyList<CertificateRecordDto>>.Ok(await _service.ListCertificatesAsync(studentId, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost("certificates/issue")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.STUDENT + "," + SecurityConstants.PARENT)]
        public async Task<IActionResult> IssueCertificate([FromBody] IssueCertificateRequest request, CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            var (pdfBytes, certNo) = await _service.IssueCertificatePdfAsync(request, cancellationToken).ConfigureAwait(false);
            return File(pdfBytes, "application/pdf", $"{certNo}.pdf");
        }

        [HttpGet("parent-wards")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.PARENT)]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<ParentWardDto>>>> ListParentWards([FromQuery] long? parentUserId, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<IReadOnlyList<ParentWardDto>>.Ok(await _service.ListParentWardsAsync(parentUserId, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpPost("parent-wards")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR)]
        public async Task<ActionResult<ApiEnvelope<long>>> LinkParentWard([FromBody] LinkParentWardRequest request, CancellationToken cancellationToken)
            => Ok(ApiEnvelope<long>.Ok(await _service.LinkParentWardAsync(request, cancellationToken).ConfigureAwait(false), GetCorrelationId()));

        [HttpGet("export")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.HOD + "," + SecurityConstants.FACULTY + "," + SecurityConstants.EXAM_CONTROLLER + "," + SecurityConstants.ACCOUNTANT)]
        public async Task<IActionResult> ExportStudents([FromQuery] string? searchTerm, [FromQuery] long? programId, [FromQuery] long? academicYearId, CancellationToken cancellationToken)
        {
            var bytes = await _service.ExportStudentsExcelAsync(searchTerm, programId, academicYearId, cancellationToken).ConfigureAwait(false);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "cms-students-directory.xlsx");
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
