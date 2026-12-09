// Author: Anushka
// Date: 2026-12-03
// Purpose: Library business logic enforcing borrowing caps, circulation conflicts, fines, OPAC reservations, and RBAC/IDOR guards.

using System.Globalization;
using System.Text.Json;
using CMS.Business.Common;
using CMS.DataAccess.Library;
using CMS.Models.Common;
using CMS.Models.Library;

namespace CMS.Business.Library
{
    public sealed class LibraryService : ILibraryService
    {
        private readonly ILibraryRepository _repository;
        private readonly IExcelExporter _excelExporter;
        private readonly ICurrentUserContext? _currentUser;
        private readonly IAuditService? _auditService;
        private readonly INotificationDispatcher? _notificationDispatcher;
        private readonly IFeeDemandIssuer? _feeDemandIssuer;

        public LibraryService(
            ILibraryRepository repository,
            IExcelExporter excelExporter,
            ICurrentUserContext? currentUser = null,
            IAuditService? auditService = null,
            INotificationDispatcher? notificationDispatcher = null,
            IFeeDemandIssuer? feeDemandIssuer = null)
        {
            ArgumentNullException.ThrowIfNull(repository);
            ArgumentNullException.ThrowIfNull(excelExporter);

            _repository = repository;
            _excelExporter = excelExporter;
            _currentUser = currentUser;
            _auditService = auditService;
            _notificationDispatcher = notificationDispatcher;
            _feeDemandIssuer = feeDemandIssuer;
        }

        public Task<IReadOnlyList<BookCatalogDto>> SearchCatalogueAsync(
            string? searchTerm = null,
            string? category = null,
            long? departmentId = null,
            bool? activeOnly = true,
            CancellationToken cancellationToken = default)
        {
            return _repository.ListBooksAsync(searchTerm, category, departmentId, activeOnly, cancellationToken);
        }

        public async Task<long> UpsertBookAsync(UpsertBookRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureLibraryManager();

            var id = await _repository.UpsertBookAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync(request.BookId.HasValue ? "UPDATE" : "CREATE", "lib.Books", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public Task<IReadOnlyList<BookCopyDto>> ListCopiesAsync(
            long? bookId = null,
            string? barcode = null,
            string? copyStatus = null,
            CancellationToken cancellationToken = default)
        {
            return _repository.ListCopiesAsync(bookId, barcode, copyStatus, cancellationToken);
        }

        public async Task<long> UpsertCopyAsync(UpsertBookCopyRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureLibraryManager();

            if (!LibraryConstants.CopyConditions.Contains(request.ConditionStatus, StringComparer.OrdinalIgnoreCase)
                || !LibraryConstants.CopyStatuses.Contains(request.CopyStatus, StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Invalid copy condition or status.", nameof(request));
            }

            var id = await _repository.UpsertCopyAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync(request.CopyId.HasValue ? "UPDATE" : "CREATE", "lib.BookCopies", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public Task<IReadOnlyList<BorrowingPolicyDto>> ListPoliciesAsync(CancellationToken cancellationToken = default)
        {
            return _repository.ListPoliciesAsync(cancellationToken);
        }

        public async Task<long> UpsertPolicyAsync(UpsertBorrowingPolicyRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureLibraryManager();

            if (!LibraryConstants.MemberTypes.Contains(request.MemberType, StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException("MemberType must be Student, Faculty, or Staff.", nameof(request));
            }

            var id = await _repository.UpsertPolicyAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync("UPSERT", "lib.BorrowingPolicies", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public Task<IReadOnlyList<LibraryMemberDto>> ListMembersAsync(
            string? memberType = null,
            long? studentId = null,
            long? facultyId = null,
            string? searchTerm = null,
            CancellationToken cancellationToken = default)
        {
            if (IsStudentOrWardScope())
            {
                studentId = ResolveScopedStudentId(studentId);
                facultyId = null;
            }
            else if (IsFacultySelfScope())
            {
                facultyId = ResolveScopedFacultyId(facultyId);
                studentId = null;
                memberType = "Faculty";
                searchTerm = null;
            }
            else
            {
                EnsureLibraryManager();
            }

            return _repository.ListMembersAsync(memberType, studentId, facultyId, searchTerm, cancellationToken);
        }

        public async Task<long> UpsertMemberAsync(UpsertLibraryMemberRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureLibraryManager();

            var id = await _repository.UpsertMemberAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync(request.MemberId.HasValue ? "UPDATE" : "CREATE", "lib.LibraryMembers", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public async Task<IReadOnlyList<BookLoanDto>> ListLoansAsync(
            long? memberId = null,
            long? studentId = null,
            string? loanStatus = null,
            bool overdueOnly = false,
            CancellationToken cancellationToken = default)
        {
            if (IsStudentOrWardScope())
            {
                studentId = ResolveScopedStudentId(studentId);
                memberId = null;
            }
            else if (IsFacultySelfScope())
            {
                var scopedFacultyId = ResolveScopedFacultyId(null);
                var ownMembers = await _repository.ListMembersAsync(facultyId: scopedFacultyId, cancellationToken: cancellationToken).ConfigureAwait(false);
                if (ownMembers.Count == 0)
                {
                    return Array.Empty<BookLoanDto>();
                }
                memberId = ownMembers[0].MemberId;
            }
            else
            {
                EnsureLibraryManager();
            }

            return await _repository.ListLoansAsync(memberId, studentId, loanStatus, overdueOnly, cancellationToken).ConfigureAwait(false);
        }

        public async Task<IssueBookResultDto> IssueLoanAsync(IssueBookRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureLibraryManager();

            if (!request.CopyId.HasValue && string.IsNullOrWhiteSpace(request.Barcode))
            {
                throw new ArgumentException("Either CopyId or Barcode must be provided.", nameof(request));
            }

            var result = await _repository.IssueLoanAsync(request, _currentUser?.UserId, null, cancellationToken).ConfigureAwait(false);
            ThrowIfDomainError(result.ResultCode, result.ResultMessage);

            await TryAuditAsync("ISSUE", "lib.BookLoans", result.LoanId ?? 0, request, cancellationToken).ConfigureAwait(false);
            return result;
        }

        public async Task<ReturnBookResultDto> ReturnLoanAsync(long loanId, ReturnBookRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureLibraryManager();

            var result = await _repository.ReturnLoanAsync(loanId, _currentUser?.UserId, request, cancellationToken).ConfigureAwait(false);
            ThrowIfDomainError(result.ResultCode, result.ResultMessage);

            if (result.FineId.HasValue && result.FineAmountInr > 0 && _feeDemandIssuer != null)
            {
                var loans = await _repository.ListLoansAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
                var returnedLoan = loans.FirstOrDefault(l => l.LoanId == loanId);
                if (returnedLoan?.StudentId.HasValue == true)
                {
                    var demand = await _feeDemandIssuer.CreateDemandFromServiceAsync(
                        new ServiceFeeDemandRequest
                        {
                            StudentId = returnedLoan.StudentId.Value,
                            AcademicYearId = 1,
                            SemesterNumber = 1,
                            SourceModule = "Library",
                            SourceRecordId = result.FineId.Value,
                            FeeHeadCode = "LIB-FINE",
                            Description = request.IsLost ? $"Lost book replacement fine: {result.BookTitle}" : $"Overdue library fine: {result.BookTitle}",
                            AmountInr = result.FineAmountInr,
                            DueDate = DateTime.UtcNow.Date.AddDays(7)
                        },
                        cancellationToken).ConfigureAwait(false);

                    await _repository.UpdateFineStatusAsync(result.FineId.Value, "Pending", _currentUser?.UserId, null, demand.DemandId, "Synced", cancellationToken).ConfigureAwait(false);
                }
            }

            if (result.PromotedReservationId.HasValue && _notificationDispatcher != null)
            {
                var recipient = !string.IsNullOrWhiteSpace(result.PromotedEmail) ? result.PromotedEmail : result.PromotedMobile;
                if (!string.IsNullOrWhiteSpace(recipient))
                {
                    await _notificationDispatcher.EnqueueAsync(
                        new NotificationDispatchRequest
                        {
                            JobType = "LIB_RESERVATION_READY",
                            Channel = !string.IsNullOrWhiteSpace(result.PromotedEmail) ? "EMAIL" : "SMS",
                            Recipient = recipient,
                            Subject = $"Reserved Book Ready for Pickup: {result.BookTitle}",
                            PayloadJson = JsonSerializer.Serialize(new
                            {
                                Body = $"Your reserved book '{result.BookTitle}' is now available for pickup at the library counter (Reservation #{result.PromotedReservationId.Value}).",
                                BookTitle = result.BookTitle,
                                ReservationId = result.PromotedReservationId.Value
                            }),
                            CorrelationId = _currentUser?.CorrelationId
                        },
                        cancellationToken).ConfigureAwait(false);
                }
            }

            await TryAuditAsync(request.IsLost ? "MARK_LOST" : "RETURN", "lib.BookLoans", loanId, result, cancellationToken).ConfigureAwait(false);
            return result;
        }

        public async Task<RenewLoanResultDto> RenewLoanAsync(long loanId, CancellationToken cancellationToken = default)
        {
            if (IsStudentOrWardScope() || IsFacultySelfScope())
            {
                var ownLoans = await ListLoansAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
                if (!ownLoans.Any(l => l.LoanId == loanId))
                {
                    throw new UnauthorizedAccessException("You may only renew your own active library loans.");
                }
            }
            else
            {
                EnsureLibraryManager();
            }

            var result = await _repository.RenewLoanAsync(loanId, cancellationToken).ConfigureAwait(false);
            ThrowIfDomainError(result.ResultCode, result.ResultMessage);

            await TryAuditAsync("RENEW", "lib.BookLoans", loanId, result, cancellationToken).ConfigureAwait(false);
            return result;
        }

        public async Task<IReadOnlyList<BookReservationDto>> ListReservationsAsync(
            long? bookId = null,
            long? memberId = null,
            long? studentId = null,
            string? status = null,
            CancellationToken cancellationToken = default)
        {
            if (IsStudentOrWardScope())
            {
                studentId = ResolveScopedStudentId(studentId);
                memberId = null;
            }
            else if (IsFacultySelfScope())
            {
                var scopedFacultyId = ResolveScopedFacultyId(null);
                var ownMembers = await _repository.ListMembersAsync(facultyId: scopedFacultyId, cancellationToken: cancellationToken).ConfigureAwait(false);
                if (ownMembers.Count == 0)
                {
                    return Array.Empty<BookReservationDto>();
                }
                memberId = ownMembers[0].MemberId;
            }
            else
            {
                EnsureLibraryManager();
            }

            return await _repository.ListReservationsAsync(bookId, memberId, studentId, status, cancellationToken).ConfigureAwait(false);
        }

        public async Task<ReservationResultDto> CreateReservationAsync(CreateReservationRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var memberId = request.MemberId;
            if (IsStudentOrWardScope())
            {
                var sid = ResolveScopedStudentId(null);
                var own = await _repository.ListMembersAsync(studentId: sid, cancellationToken: cancellationToken).ConfigureAwait(false);
                if (own.Count == 0)
                {
                    throw new InvalidOperationException("No active library membership found for student.");
                }
                if (memberId > 0 && own.All(m => m.MemberId != memberId))
                {
                    throw new UnauthorizedAccessException("Students may only reserve books using their own membership.");
                }
                memberId = own[0].MemberId;
            }
            else if (IsFacultySelfScope())
            {
                var scopedFacultyId = ResolveScopedFacultyId(null);
                var own = await _repository.ListMembersAsync(facultyId: scopedFacultyId, cancellationToken: cancellationToken).ConfigureAwait(false);
                if (own.Count == 0)
                {
                    throw new InvalidOperationException("No active library membership found for faculty.");
                }
                if (memberId > 0 && own.All(m => m.MemberId != memberId))
                {
                    throw new UnauthorizedAccessException("Faculty may only reserve books using their own membership.");
                }
                memberId = own[0].MemberId;
            }
            else
            {
                EnsureLibraryManager();
            }

            var result = await _repository.CreateReservationAsync(request.BookId, memberId, cancellationToken).ConfigureAwait(false);
            ThrowIfDomainError(result.ResultCode, result.ResultMessage);

            await TryAuditAsync("RESERVE", "lib.BookReservations", result.ReservationId ?? 0, new { request.BookId, MemberId = memberId }, cancellationToken).ConfigureAwait(false);
            return result;
        }

        public async Task<int> CancelReservationAsync(long reservationId, CancellationToken cancellationToken = default)
        {
            if (IsStudentOrWardScope() || IsFacultySelfScope())
            {
                var ownReservations = await ListReservationsAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
                if (ownReservations.All(r => r.ReservationId != reservationId))
                {
                    throw new UnauthorizedAccessException("You may only cancel your own reservations.");
                }
            }
            else
            {
                EnsureLibraryManager();
            }

            var updated = await _repository.CancelReservationAsync(reservationId, cancellationToken).ConfigureAwait(false);
            if (updated == 0)
            {
                throw new KeyNotFoundException($"Open reservation {reservationId} was not found.");
            }

            await TryAuditAsync("CANCEL_RESERVATION", "lib.BookReservations", reservationId, new { ReservationId = reservationId }, cancellationToken).ConfigureAwait(false);
            return updated;
        }

        public Task<IReadOnlyList<LibraryFineDto>> ListFinesAsync(
            long? memberId = null,
            long? studentId = null,
            string? fineStatus = null,
            CancellationToken cancellationToken = default)
        {
            if (IsStudentOrWardScope())
            {
                studentId = ResolveScopedStudentId(studentId);
                memberId = null;
            }
            else
            {
                EnsureLibraryManager();
            }

            return _repository.ListFinesAsync(memberId, studentId, fineStatus, cancellationToken);
        }

        public async Task<int> UpdateFineStatusAsync(long fineId, UpdateLibraryFineStatusRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureLibraryManager();

            if (!LibraryConstants.FineStatuses.Contains(request.FineStatus, StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException("FineStatus must be Pending, Paid, or Waived.", nameof(request));
            }

            var normalized = char.ToUpperInvariant(request.FineStatus.Trim()[0]) + request.FineStatus.Trim()[1..].ToLowerInvariant();
            var updated = await _repository.UpdateFineStatusAsync(
                fineId,
                normalized,
                _currentUser?.UserId,
                request.WaiveReason,
                request.FeeDemandId,
                request.FeeSyncStatus,
                cancellationToken).ConfigureAwait(false);

            if (updated == 0)
            {
                throw new KeyNotFoundException($"Library fine {fineId} was not found.");
            }

            await TryAuditAsync("FINE_" + normalized.ToUpperInvariant(), "lib.LibraryFines", fineId, request, cancellationToken).ConfigureAwait(false);
            return updated;
        }

        public async Task<byte[]> ExportCatalogueExcelAsync(string? searchTerm = null, CancellationToken cancellationToken = default)
        {
            var books = await SearchCatalogueAsync(searchTerm, null, null, null, cancellationToken).ConfigureAwait(false);
            return _excelExporter.Export(new ExcelExportRequest
            {
                SheetName = "Library_Catalogue",
                Title = "Library Book Catalogue and Stock Summary",
                Headers = new[] { "ISBN13", "Title", "Authors", "Category", "Rack", "TotalCopies", "Available", "Issued", "Holds", "CostINR" },
                Rows = books.Select(b => (IReadOnlyList<object?>)new object?[]
                {
                    b.ISBN13, b.Title, b.Authors, b.Category, b.ShelfLocation, b.TotalCopies, b.AvailableCopies, b.IssuedCopies, b.ActiveReservations, b.ReplacementCostInr
                }).ToList()
            });
        }

        private static void ThrowIfDomainError(int code, string message)
        {
            if (code == 0)
            {
                return;
            }

            if (code == -1)
            {
                throw new KeyNotFoundException(message);
            }

            throw new InvalidOperationException(message);
        }

        private void EnsureLibraryManager()
        {
            if (_currentUser == null)
            {
                return;
            }
            if (!_currentUser.IsAuthenticated)
            {
                throw new UnauthorizedAccessException("Authentication is required.");
            }

            if (!_currentUser.HasAnyRole(SecurityConstants.LIBRARIAN, SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR))
            {
                  throw new UnauthorizedAccessException("Librarian or Admin role is required for this operation.");
            }
        }

        private bool IsStudentOrWardScope()
        {
            return _currentUser != null
                && _currentUser.IsAuthenticated
                && _currentUser.HasAnyRole(SecurityConstants.STUDENT, SecurityConstants.PARENT)
                && !_currentUser.HasAnyRole(SecurityConstants.LIBRARIAN, SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR);
        }

        private bool IsFacultySelfScope()
        {
            return _currentUser != null
                && _currentUser.IsAuthenticated
                && _currentUser.IsInRole(SecurityConstants.FACULTY)
                && !_currentUser.HasAnyRole(SecurityConstants.LIBRARIAN, SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR);
        }

        private long ResolveScopedFacultyId(long? requestedFacultyId)
        {
            if (!_currentUser!.FacultyId.HasValue)
            {
                throw new UnauthorizedAccessException("Faculty context missing.");
            }
            if (requestedFacultyId.HasValue && requestedFacultyId.Value != _currentUser.FacultyId.Value)
            {
                throw new UnauthorizedAccessException("Faculty may only access their own library records.");
            }
            return _currentUser.FacultyId.Value;
        }

        private long ResolveScopedStudentId(long? requestedStudentId)
        {
            if (_currentUser!.IsInRole(SecurityConstants.STUDENT))
            {
                if (!_currentUser.StudentId.HasValue)
                {
                    throw new UnauthorizedAccessException("Student context missing.");
                }
                if (requestedStudentId.HasValue && requestedStudentId.Value != _currentUser.StudentId.Value)
                {
                    throw new UnauthorizedAccessException("Students may only access their own library records.");
                }
                return _currentUser.StudentId.Value;
            }

            if (_currentUser.WardStudentIds.Count == 0)
            {
                throw new UnauthorizedAccessException("Parent ward link missing.");
            }
            if (requestedStudentId.HasValue && !_currentUser.WardStudentIds.Contains(requestedStudentId.Value))
            {
                throw new UnauthorizedAccessException("Parents may only access linked ward library records.");
            }
            return requestedStudentId ?? _currentUser.WardStudentIds[0];
        }

        private async Task TryAuditAsync(string action, string entityName, long entityId, object payload, CancellationToken cancellationToken)
        {
            if (_auditService == null)
            {
                return;
            }

            await _auditService.WriteAsync(
                new AuditLogWriteRequest
                {
                    UserId = _currentUser?.UserId,
                    Action = action,
                    EntityName = entityName,
                    EntityId = entityId.ToString(CultureInfo.InvariantCulture),
                    NewValuesJson = JsonSerializer.Serialize(payload),
                    IpAddress = _currentUser?.IpAddress,
                    CorrelationId = _currentUser?.CorrelationId
                },
                cancellationToken).ConfigureAwait(false);
        }
    }
}
