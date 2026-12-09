// Author: Anushka
// Date: 2026-12-03
// Purpose: REST API controller for Module 10 Library (catalogue, OPAC, circulation, reservations, fines).

using CMS.Business.Library;
using CMS.Models.Common;
using CMS.Models.Library;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CMS.Api.Controllers.Library
{
    [ApiController]
    [Authorize]
    [Route("api/v1/library")]
    public sealed class LibraryController : ControllerBase
    {
        private readonly ILibraryService _service;
        private readonly IServiceProvider _serviceProvider;

        public LibraryController(ILibraryService service, IServiceProvider serviceProvider)
        {
            ArgumentNullException.ThrowIfNull(service);
            ArgumentNullException.ThrowIfNull(serviceProvider);
            _service = service;
            _serviceProvider = serviceProvider;
        }

        [HttpGet("books")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<BookCatalogDto>>>> ListBooks(
            [FromQuery] string? searchTerm,
            [FromQuery] string? category,
            [FromQuery] long? departmentId,
            [FromQuery] bool? activeOnly = true,
            CancellationToken cancellationToken = default)
        {
            var items = await _service.SearchCatalogueAsync(searchTerm, category, departmentId, activeOnly, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<BookCatalogDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpPost("books")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.LIBRARIAN)]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertBook([FromBody] UpsertBookRequest request, CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            var id = await _service.UpsertBookAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
        }

        [HttpGet("books/export")]
        public async Task<IActionResult> ExportCatalogue([FromQuery] string? searchTerm, CancellationToken cancellationToken)
        {
            var bytes = await _service.ExportCatalogueExcelAsync(searchTerm, cancellationToken).ConfigureAwait(false);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "cms-library-catalogue.xlsx");
        }

        [HttpGet("copies")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<BookCopyDto>>>> ListCopies(
            [FromQuery] long? bookId,
            [FromQuery] string? barcode,
            [FromQuery] string? copyStatus,
            CancellationToken cancellationToken)
        {
            var items = await _service.ListCopiesAsync(bookId, barcode, copyStatus, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<BookCopyDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpPost("copies")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.LIBRARIAN)]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertCopy([FromBody] UpsertBookCopyRequest request, CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            var id = await _service.UpsertCopyAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
        }

        [HttpGet("policies")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<BorrowingPolicyDto>>>> ListPolicies(CancellationToken cancellationToken)
        {
            var items = await _service.ListPoliciesAsync(cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<BorrowingPolicyDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpPost("policies")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.LIBRARIAN)]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertPolicy([FromBody] UpsertBorrowingPolicyRequest request, CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            var id = await _service.UpsertPolicyAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
        }

        [HttpGet("members")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.LIBRARIAN + "," + SecurityConstants.STUDENT + "," + SecurityConstants.PARENT + "," + SecurityConstants.FACULTY)]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<LibraryMemberDto>>>> ListMembers(
            [FromQuery] string? memberType,
            [FromQuery] long? studentId,
            [FromQuery] long? facultyId,
            [FromQuery] string? searchTerm,
            CancellationToken cancellationToken)
        {
            var items = await _service.ListMembersAsync(memberType, studentId, facultyId, searchTerm, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<LibraryMemberDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpPost("members")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.LIBRARIAN)]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertMember([FromBody] UpsertLibraryMemberRequest request, CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            var id = await _service.UpsertMemberAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
        }

        [HttpGet("loans")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<BookLoanDto>>>> ListLoans(
            [FromQuery] long? memberId,
            [FromQuery] long? studentId,
            [FromQuery] string? loanStatus,
            [FromQuery] bool overdueOnly = false,
            CancellationToken cancellationToken = default)
        {
            var items = await _service.ListLoansAsync(memberId, studentId, loanStatus, overdueOnly, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<BookLoanDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpPost("loans/issue")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.LIBRARIAN)]
        public async Task<ActionResult<ApiEnvelope<IssueBookResultDto>>> IssueLoan([FromBody] IssueBookRequest request, CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                var result = await _service.IssueLoanAsync(request, cancellationToken).ConfigureAwait(false);
                return Ok(ApiEnvelope<IssueBookResultDto>.Ok(result, GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<IssueBookResultDto>.Fail("Loan Issue Conflict", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpPost("loans/{loanId:long}/return")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.LIBRARIAN)]
        public async Task<ActionResult<ApiEnvelope<ReturnBookResultDto>>> ReturnLoan(long loanId, [FromBody] ReturnBookRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var result = await _service.ReturnLoanAsync(loanId, request, cancellationToken).ConfigureAwait(false);
                return Ok(ApiEnvelope<ReturnBookResultDto>.Ok(result, GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<ReturnBookResultDto>.Fail("Loan Return Conflict", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpPost("loans/{loanId:long}/renew")]
        public async Task<ActionResult<ApiEnvelope<RenewLoanResultDto>>> RenewLoan(long loanId, CancellationToken cancellationToken)
        {
            try
            {
                var result = await _service.RenewLoanAsync(loanId, cancellationToken).ConfigureAwait(false);
                return Ok(ApiEnvelope<RenewLoanResultDto>.Ok(result, GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<RenewLoanResultDto>.Fail("Loan Renewal Denied", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpGet("reservations")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<BookReservationDto>>>> ListReservations(
            [FromQuery] long? bookId,
            [FromQuery] long? memberId,
            [FromQuery] long? studentId,
            [FromQuery] string? status,
            CancellationToken cancellationToken)
        {
            var items = await _service.ListReservationsAsync(bookId, memberId, studentId, status, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<BookReservationDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpPost("reservations")]
        public async Task<ActionResult<ApiEnvelope<ReservationResultDto>>> CreateReservation([FromBody] CreateReservationRequest request, CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                var result = await _service.CreateReservationAsync(request, cancellationToken).ConfigureAwait(false);
                return Ok(ApiEnvelope<ReservationResultDto>.Ok(result, GetCorrelationId()));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiEnvelope<ReservationResultDto>.Fail("Reservation Conflict", StatusCodes.Status409Conflict, ex.Message, GetCorrelationId(), HttpContext.Request.Path.Value));
            }
        }

        [HttpPost("reservations/{reservationId:long}/cancel")]
        public async Task<ActionResult<ApiEnvelope<int>>> CancelReservation(long reservationId, CancellationToken cancellationToken)
        {
            var updated = await _service.CancelReservationAsync(reservationId, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<int>.Ok(updated, GetCorrelationId()));
        }

        [HttpGet("fines")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<LibraryFineDto>>>> ListFines(
            [FromQuery] long? memberId,
            [FromQuery] long? studentId,
            [FromQuery] string? fineStatus,
            CancellationToken cancellationToken)
        {
            var items = await _service.ListFinesAsync(memberId, studentId, fineStatus, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<LibraryFineDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpPost("fines/{fineId:long}/status")]
        [Authorize(Roles = SecurityConstants.SUPER_ADMIN + "," + SecurityConstants.PRINCIPAL + "," + SecurityConstants.REGISTRAR + "," + SecurityConstants.LIBRARIAN)]
        public async Task<ActionResult<ApiEnvelope<int>>> UpdateFineStatus(long fineId, [FromBody] UpdateLibraryFineStatusRequest request, CancellationToken cancellationToken)
        {
            var updated = await _service.UpdateFineStatusAsync(fineId, request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<int>.Ok(updated, GetCorrelationId()));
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
