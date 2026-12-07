// Author: Anushka
// Date: 2026-12-03
// Purpose: Service contract for Module 10 Library (FR-LIB-01..04).

using CMS.Models.Library;

namespace CMS.Business.Library
{
    public interface ILibraryService
    {
        Task<IReadOnlyList<BookCatalogDto>> SearchCatalogueAsync(string? searchTerm = null, string? category = null, long? departmentId = null, bool? activeOnly = true, CancellationToken cancellationToken = default);
        Task<long> UpsertBookAsync(UpsertBookRequest request, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<BookCopyDto>> ListCopiesAsync(long? bookId = null, string? barcode = null, string? copyStatus = null, CancellationToken cancellationToken = default);
        Task<long> UpsertCopyAsync(UpsertBookCopyRequest request, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<BorrowingPolicyDto>> ListPoliciesAsync(CancellationToken cancellationToken = default);
        Task<long> UpsertPolicyAsync(UpsertBorrowingPolicyRequest request, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<LibraryMemberDto>> ListMembersAsync(string? memberType = null, long? studentId = null, long? facultyId = null, string? searchTerm = null, CancellationToken cancellationToken = default);
        Task<long> UpsertMemberAsync(UpsertLibraryMemberRequest request, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<BookLoanDto>> ListLoansAsync(long? memberId = null, long? studentId = null, string? loanStatus = null, bool overdueOnly = false, CancellationToken cancellationToken = default);
        Task<IssueBookResultDto> IssueLoanAsync(IssueBookRequest request, CancellationToken cancellationToken = default);
        Task<ReturnBookResultDto> ReturnLoanAsync(long loanId, ReturnBookRequest request, CancellationToken cancellationToken = default);
        Task<RenewLoanResultDto> RenewLoanAsync(long loanId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<BookReservationDto>> ListReservationsAsync(long? bookId = null, long? memberId = null, long? studentId = null, string? status = null, CancellationToken cancellationToken = default);
        Task<ReservationResultDto> CreateReservationAsync(CreateReservationRequest request, CancellationToken cancellationToken = default);
        Task<int> CancelReservationAsync(long reservationId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<LibraryFineDto>> ListFinesAsync(long? memberId = null, long? studentId = null, string? fineStatus = null, CancellationToken cancellationToken = default);
        Task<int> UpdateFineStatusAsync(long fineId, UpdateLibraryFineStatusRequest request, CancellationToken cancellationToken = default);
        Task<byte[]> ExportCatalogueExcelAsync(string? searchTerm = null, CancellationToken cancellationToken = default);
    }
}
