// Author: Anushka
// Date: 2026-12-03
// Purpose: ADO.NET stored procedure repository for Module 10 Library (lib schema).

using System.Data;
using CMS.DataAccess.Core;
using CMS.Models.Library;

namespace CMS.DataAccess.Library
{
    public sealed class SqlLibraryRepository : ILibraryRepository
    {
        private readonly ISqlHelper _sqlHelper;

        public SqlLibraryRepository(ISqlHelper sqlHelper)
        {
            ArgumentNullException.ThrowIfNull(sqlHelper);
            _sqlHelper = sqlHelper;
        }

        public Task<IReadOnlyList<BookCatalogDto>> ListBooksAsync(
            string? searchTerm = null,
            string? category = null,
            long? departmentId = null,
            bool? activeOnly = true,
            CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[lib].[usp_LIB_Book_List]",
                MapBookCatalog,
                new[]
                {
                    SqlParameterHelper.InputString("@SearchTerm", searchTerm, 150),
                    SqlParameterHelper.InputString("@Category", category, 80),
                    SqlParameterHelper.InputBigInt("@DepartmentId", departmentId),
                    SqlParameterHelper.InputBool("@ActiveOnly", activeOnly)
                },
                cancellationToken);
        }

        public async Task<long> UpsertBookAsync(UpsertBookRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteScalarAsync<long>(
                "[lib].[usp_LIB_Book_Upsert]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@BookId", request.BookId),
                    SqlParameterHelper.InputString("@ISBN13", request.ISBN13, 20),
                    SqlParameterHelper.InputString("@Title", request.Title, 250),
                    SqlParameterHelper.InputString("@Authors", request.Authors, 250),
                    SqlParameterHelper.InputString("@Publisher", request.Publisher, 150),
                    SqlParameterHelper.InputInt("@PublicationYear", request.PublicationYear),
                    SqlParameterHelper.InputString("@Category", request.Category, 80),
                    SqlParameterHelper.InputBigInt("@DepartmentId", request.DepartmentId),
                    SqlParameterHelper.InputString("@ShelfLocation", request.ShelfLocation, 64),
                    SqlParameterHelper.Input("@ReplacementCostInr", SqlDbType.Decimal, request.ReplacementCostInr),
                    SqlParameterHelper.InputBool("@IsActive", request.IsActive)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public Task<IReadOnlyList<BookCopyDto>> ListCopiesAsync(
            long? bookId = null,
            string? barcode = null,
            string? copyStatus = null,
            CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[lib].[usp_LIB_Copy_List]",
                MapBookCopy,
                new[]
                {
                    SqlParameterHelper.InputBigInt("@BookId", bookId),
                    SqlParameterHelper.InputString("@Barcode", barcode, 48),
                    SqlParameterHelper.InputString("@CopyStatus", copyStatus, 32)
                },
                cancellationToken);
        }

        public async Task<long> UpsertCopyAsync(UpsertBookCopyRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteScalarAsync<long>(
                "[lib].[usp_LIB_Copy_Upsert]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@CopyId", request.CopyId),
                    SqlParameterHelper.InputBigInt("@BookId", request.BookId),
                    SqlParameterHelper.InputString("@Barcode", request.Barcode, 48),
                    SqlParameterHelper.InputString("@AccessionNo", request.AccessionNo, 48),
                    SqlParameterHelper.InputString("@ConditionStatus", request.ConditionStatus, 32),
                    SqlParameterHelper.InputString("@CopyStatus", request.CopyStatus, 32),
                    SqlParameterHelper.Input("@AcquiredDate", SqlDbType.Date, request.AcquiredDate?.Date)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public Task<IReadOnlyList<BorrowingPolicyDto>> ListPoliciesAsync(CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync("[lib].[usp_LIB_Policy_List]", MapPolicy, null, cancellationToken);
        }

        public async Task<long> UpsertPolicyAsync(UpsertBorrowingPolicyRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteScalarAsync<long>(
                "[lib].[usp_LIB_Policy_Upsert]",
                new[]
                {
                    SqlParameterHelper.InputString("@MemberType", request.MemberType, 32),
                    SqlParameterHelper.InputInt("@MaxBooksAllowed", request.MaxBooksAllowed),
                    SqlParameterHelper.InputInt("@LoanDays", request.LoanDays),
                    SqlParameterHelper.InputInt("@MaxRenewals", request.MaxRenewals),
                    SqlParameterHelper.Input("@FinePerDayInr", SqlDbType.Decimal, request.FinePerDayInr),
                    SqlParameterHelper.InputInt("@GraceDays", request.GraceDays),
                    SqlParameterHelper.InputBool("@IsActive", request.IsActive)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public Task<IReadOnlyList<LibraryMemberDto>> ListMembersAsync(
            string? memberType = null,
            long? studentId = null,
            long? facultyId = null,
            string? searchTerm = null,
            CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[lib].[usp_LIB_Member_List]",
                MapMember,
                new[]
                {
                    SqlParameterHelper.InputString("@MemberType", memberType, 32),
                    SqlParameterHelper.InputBigInt("@StudentId", studentId),
                    SqlParameterHelper.InputBigInt("@FacultyId", facultyId),
                    SqlParameterHelper.InputString("@SearchTerm", searchTerm, 150)
                },
                cancellationToken);
        }

        public async Task<long> UpsertMemberAsync(UpsertLibraryMemberRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteScalarAsync<long>(
                "[lib].[usp_LIB_Member_Upsert]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@MemberId", request.MemberId),
                    SqlParameterHelper.InputString("@MemberCode", request.MemberCode, 32),
                    SqlParameterHelper.InputString("@MemberType", request.MemberType, 32),
                    SqlParameterHelper.InputBigInt("@StudentId", request.StudentId),
                    SqlParameterHelper.InputBigInt("@FacultyId", request.FacultyId),
                    SqlParameterHelper.InputBigInt("@UserId", request.UserId),
                    SqlParameterHelper.InputString("@FullName", request.FullName, 150),
                    SqlParameterHelper.InputString("@Email", request.Email, 256),
                    SqlParameterHelper.InputString("@Mobile", request.Mobile, 20),
                    SqlParameterHelper.InputBigInt("@DepartmentId", request.DepartmentId),
                    SqlParameterHelper.InputBool("@IsBlocked", request.IsBlocked),
                    SqlParameterHelper.InputString("@BlockReason", request.BlockReason, 250),
                    SqlParameterHelper.InputBool("@IsActive", request.IsActive)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public Task<IReadOnlyList<BookLoanDto>> ListLoansAsync(
            long? memberId = null,
            long? studentId = null,
            string? loanStatus = null,
            bool overdueOnly = false,
            CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[lib].[usp_LIB_Loan_List]",
                MapLoan,
                new[]
                {
                    SqlParameterHelper.InputBigInt("@MemberId", memberId),
                    SqlParameterHelper.InputBigInt("@StudentId", studentId),
                    SqlParameterHelper.InputString("@LoanStatus", loanStatus, 24),
                    SqlParameterHelper.InputBool("@OverdueOnly", overdueOnly)
                },
                cancellationToken);
        }

        public async Task<IssueBookResultDto> IssueLoanAsync(
            IssueBookRequest request,
            long? issuedByUserId,
            DateTime? issuedAtUtc = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteSingleAsync(
                "[lib].[usp_LIB_Loan_Issue]",
                r => new IssueBookResultDto
                {
                    ResultCode = r.GetInt32(r.GetOrdinal("ResultCode")),
                    ResultMessage = r.GetString(r.GetOrdinal("ResultMessage")),
                    LoanId = r.IsDBNull(r.GetOrdinal("LoanId")) ? null : r.GetInt64(r.GetOrdinal("LoanId")),
                    DueDateUtc = r.IsDBNull(r.GetOrdinal("DueDateUtc")) ? null : r.GetDateTime(r.GetOrdinal("DueDateUtc")),
                    BookTitle = r.IsDBNull(r.GetOrdinal("BookTitle")) ? null : r.GetString(r.GetOrdinal("BookTitle"))
                },
                new[]
                {
                    SqlParameterHelper.InputBigInt("@MemberId", request.MemberId),
                    SqlParameterHelper.InputBigInt("@CopyId", request.CopyId),
                    SqlParameterHelper.InputString("@Barcode", request.Barcode, 48),
                    SqlParameterHelper.InputBigInt("@IssuedByUserId", issuedByUserId),
                    SqlParameterHelper.InputDateTime2("@IssuedAtUtc", issuedAtUtc),
                    SqlParameterHelper.InputString("@Remarks", request.Remarks, 300)
                },
                cancellationToken).ConfigureAwait(false) ?? new IssueBookResultDto { ResultCode = -1, ResultMessage = "No response from Library issue procedure." };
        }

        public async Task<ReturnBookResultDto> ReturnLoanAsync(
            long loanId,
            long? returnedByUserId,
            ReturnBookRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteSingleAsync(
                "[lib].[usp_LIB_Loan_Return]",
                r => new ReturnBookResultDto
                {
                    ResultCode = r.GetInt32(r.GetOrdinal("ResultCode")),
                    ResultMessage = r.GetString(r.GetOrdinal("ResultMessage")),
                    FineId = r.IsDBNull(r.GetOrdinal("FineId")) ? null : r.GetInt64(r.GetOrdinal("FineId")),
                    FineAmountInr = r.GetDecimal(r.GetOrdinal("FineAmountInr")),
                    PromotedReservationId = r.IsDBNull(r.GetOrdinal("PromotedReservationId")) ? null : r.GetInt64(r.GetOrdinal("PromotedReservationId")),
                    PromotedEmail = r.IsDBNull(r.GetOrdinal("PromotedEmail")) ? null : r.GetString(r.GetOrdinal("PromotedEmail")),
                    PromotedMobile = r.IsDBNull(r.GetOrdinal("PromotedMobile")) ? null : r.GetString(r.GetOrdinal("PromotedMobile")),
                    BookTitle = r.IsDBNull(r.GetOrdinal("BookTitle")) ? null : r.GetString(r.GetOrdinal("BookTitle"))
                },
                new[]
                {
                    SqlParameterHelper.InputBigInt("@LoanId", loanId),
                    SqlParameterHelper.InputBigInt("@ReturnedByUserId", returnedByUserId),
                    SqlParameterHelper.InputBool("@IsLost", request.IsLost),
                    SqlParameterHelper.InputString("@ConditionStatus", request.ConditionStatus, 32),
                    SqlParameterHelper.InputDateTime2("@ReturnedAtUtc", request.ReturnedAtUtc),
                    SqlParameterHelper.InputString("@Remarks", request.Remarks, 300)
                },
                cancellationToken).ConfigureAwait(false) ?? new ReturnBookResultDto { ResultCode = -1, ResultMessage = "No response from Library return procedure." };
        }

        public async Task<RenewLoanResultDto> RenewLoanAsync(long loanId, CancellationToken cancellationToken = default)
        {
            return await _sqlHelper.ExecuteSingleAsync(
                "[lib].[usp_LIB_Loan_Renew]",
                r => new RenewLoanResultDto
                {
                    ResultCode = r.GetInt32(r.GetOrdinal("ResultCode")),
                    ResultMessage = r.GetString(r.GetOrdinal("ResultMessage")),
                    NewDueDateUtc = r.IsDBNull(r.GetOrdinal("NewDueDateUtc")) ? null : r.GetDateTime(r.GetOrdinal("NewDueDateUtc")),
                    RenewalCount = r.GetInt32(r.GetOrdinal("RenewalCount"))
                },
                new[] { SqlParameterHelper.InputBigInt("@LoanId", loanId) },
                cancellationToken).ConfigureAwait(false) ?? new RenewLoanResultDto { ResultCode = -1, ResultMessage = "No response from Library renew procedure." };
        }

        public Task<IReadOnlyList<BookReservationDto>> ListReservationsAsync(
            long? bookId = null,
            long? memberId = null,
            long? studentId = null,
            string? status = null,
            CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[lib].[usp_LIB_Reservation_List]",
                MapReservation,
                new[]
                {
                    SqlParameterHelper.InputBigInt("@BookId", bookId),
                    SqlParameterHelper.InputBigInt("@MemberId", memberId),
                    SqlParameterHelper.InputBigInt("@StudentId", studentId),
                    SqlParameterHelper.InputString("@Status", status, 24)
                },
                cancellationToken);
        }

        public async Task<ReservationResultDto> CreateReservationAsync(long bookId, long memberId, CancellationToken cancellationToken = default)
        {
            return await _sqlHelper.ExecuteSingleAsync(
                "[lib].[usp_LIB_Reservation_Create]",
                r => new ReservationResultDto
                {
                    ResultCode = r.GetInt32(r.GetOrdinal("ResultCode")),
                    ResultMessage = r.GetString(r.GetOrdinal("ResultMessage")),
                    ReservationId = r.IsDBNull(r.GetOrdinal("ReservationId")) ? null : r.GetInt64(r.GetOrdinal("ReservationId"))
                },
                new[]
                {
                    SqlParameterHelper.InputBigInt("@BookId", bookId),
                    SqlParameterHelper.InputBigInt("@MemberId", memberId)
                },
                cancellationToken).ConfigureAwait(false) ?? new ReservationResultDto { ResultCode = -1, ResultMessage = "No response from reservation procedure." };
        }

        public async Task<int> CancelReservationAsync(long reservationId, CancellationToken cancellationToken = default)
        {
            return await _sqlHelper.ExecuteScalarAsync<int>(
                "[lib].[usp_LIB_Reservation_Cancel]",
                new[] { SqlParameterHelper.InputBigInt("@ReservationId", reservationId) },
                cancellationToken).ConfigureAwait(false);
        }

        public Task<IReadOnlyList<LibraryFineDto>> ListFinesAsync(
            long? memberId = null,
            long? studentId = null,
            string? fineStatus = null,
            CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[lib].[usp_LIB_Fine_List]",
                MapFine,
                new[]
                {
                    SqlParameterHelper.InputBigInt("@MemberId", memberId),
                    SqlParameterHelper.InputBigInt("@StudentId", studentId),
                    SqlParameterHelper.InputString("@FineStatus", fineStatus, 24)
                },
                cancellationToken);
        }

        public async Task<int> UpdateFineStatusAsync(
            long fineId,
            string fineStatus,
            long? actorUserId,
            string? waiveReason,
            long? feeDemandId,
            string? feeSyncStatus,
            CancellationToken cancellationToken = default)
        {
            return await _sqlHelper.ExecuteScalarAsync<int>(
                "[lib].[usp_LIB_Fine_UpdateStatus]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@FineId", fineId),
                    SqlParameterHelper.InputString("@FineStatus", fineStatus, 24),
                    SqlParameterHelper.InputBigInt("@ActorUserId", actorUserId),
                    SqlParameterHelper.InputString("@WaiveReason", waiveReason, 250),
                    SqlParameterHelper.InputBigInt("@FeeDemandId", feeDemandId),
                    SqlParameterHelper.InputString("@FeeSyncStatus", feeSyncStatus, 32)
                },
                cancellationToken).ConfigureAwait(false);
        }

        private static BookCatalogDto MapBookCatalog(IDataRecord r) => new()
        {
            BookId = r.GetInt64(r.GetOrdinal("BookId")),
            ISBN13 = r.GetString(r.GetOrdinal("ISBN13")),
            Title = r.GetString(r.GetOrdinal("Title")),
            Authors = r.GetString(r.GetOrdinal("Authors")),
            Publisher = r.IsDBNull(r.GetOrdinal("Publisher")) ? null : r.GetString(r.GetOrdinal("Publisher")),
            PublicationYear = r.IsDBNull(r.GetOrdinal("PublicationYear")) ? null : r.GetInt32(r.GetOrdinal("PublicationYear")),
            Category = r.GetString(r.GetOrdinal("Category")),
            DepartmentId = r.IsDBNull(r.GetOrdinal("DepartmentId")) ? null : r.GetInt64(r.GetOrdinal("DepartmentId")),
            DepartmentCode = r.IsDBNull(r.GetOrdinal("DepartmentCode")) ? null : r.GetString(r.GetOrdinal("DepartmentCode")),
            ShelfLocation = r.GetString(r.GetOrdinal("ShelfLocation")),
            ReplacementCostInr = r.GetDecimal(r.GetOrdinal("ReplacementCostInr")),
            IsActive = r.GetBoolean(r.GetOrdinal("IsActive")),
            TotalCopies = r.GetInt32(r.GetOrdinal("TotalCopies")),
            AvailableCopies = r.GetInt32(r.GetOrdinal("AvailableCopies")),
            IssuedCopies = r.GetInt32(r.GetOrdinal("IssuedCopies")),
            ActiveReservations = r.GetInt32(r.GetOrdinal("ActiveReservations")),
            UpdatedAtUtc = r.GetDateTime(r.GetOrdinal("UpdatedAtUtc"))
        };

        private static BookCopyDto MapBookCopy(IDataRecord r) => new()
        {
            CopyId = r.GetInt64(r.GetOrdinal("CopyId")),
            BookId = r.GetInt64(r.GetOrdinal("BookId")),
            ISBN13 = r.GetString(r.GetOrdinal("ISBN13")),
            BookTitle = r.GetString(r.GetOrdinal("BookTitle")),
            Authors = r.GetString(r.GetOrdinal("Authors")),
            Barcode = r.GetString(r.GetOrdinal("Barcode")),
            AccessionNo = r.GetString(r.GetOrdinal("AccessionNo")),
            ConditionStatus = r.GetString(r.GetOrdinal("ConditionStatus")),
            CopyStatus = r.GetString(r.GetOrdinal("CopyStatus")),
            AcquiredDate = r.IsDBNull(r.GetOrdinal("AcquiredDate")) ? null : r.GetDateTime(r.GetOrdinal("AcquiredDate")),
            UpdatedAtUtc = r.GetDateTime(r.GetOrdinal("UpdatedAtUtc"))
        };

        private static BorrowingPolicyDto MapPolicy(IDataRecord r) => new()
        {
            PolicyId = r.GetInt64(r.GetOrdinal("PolicyId")),
            MemberType = r.GetString(r.GetOrdinal("MemberType")),
            MaxBooksAllowed = r.GetInt32(r.GetOrdinal("MaxBooksAllowed")),
            LoanDays = r.GetInt32(r.GetOrdinal("LoanDays")),
            MaxRenewals = r.GetInt32(r.GetOrdinal("MaxRenewals")),
            FinePerDayInr = r.GetDecimal(r.GetOrdinal("FinePerDayInr")),
            GraceDays = r.GetInt32(r.GetOrdinal("GraceDays")),
            IsActive = r.GetBoolean(r.GetOrdinal("IsActive")),
            UpdatedAtUtc = r.GetDateTime(r.GetOrdinal("UpdatedAtUtc"))
        };

        private static LibraryMemberDto MapMember(IDataRecord r) => new()
        {
            MemberId = r.GetInt64(r.GetOrdinal("MemberId")),
            MemberCode = r.GetString(r.GetOrdinal("MemberCode")),
            MemberType = r.GetString(r.GetOrdinal("MemberType")),
            StudentId = r.IsDBNull(r.GetOrdinal("StudentId")) ? null : r.GetInt64(r.GetOrdinal("StudentId")),
            FacultyId = r.IsDBNull(r.GetOrdinal("FacultyId")) ? null : r.GetInt64(r.GetOrdinal("FacultyId")),
            UserId = r.IsDBNull(r.GetOrdinal("UserId")) ? null : r.GetInt64(r.GetOrdinal("UserId")),
            FullName = r.GetString(r.GetOrdinal("FullName")),
            Email = r.IsDBNull(r.GetOrdinal("Email")) ? null : r.GetString(r.GetOrdinal("Email")),
            Mobile = r.IsDBNull(r.GetOrdinal("Mobile")) ? null : r.GetString(r.GetOrdinal("Mobile")),
            DepartmentId = r.IsDBNull(r.GetOrdinal("DepartmentId")) ? null : r.GetInt64(r.GetOrdinal("DepartmentId")),
            DepartmentCode = r.IsDBNull(r.GetOrdinal("DepartmentCode")) ? null : r.GetString(r.GetOrdinal("DepartmentCode")),
            IsBlocked = r.GetBoolean(r.GetOrdinal("IsBlocked")),
            BlockReason = r.IsDBNull(r.GetOrdinal("BlockReason")) ? null : r.GetString(r.GetOrdinal("BlockReason")),
            IsActive = r.GetBoolean(r.GetOrdinal("IsActive")),
            ActiveLoanCount = r.GetInt32(r.GetOrdinal("ActiveLoanCount")),
            PendingFineInr = r.GetDecimal(r.GetOrdinal("PendingFineInr"))
        };

        private static BookLoanDto MapLoan(IDataRecord r) => new()
        {
            LoanId = r.GetInt64(r.GetOrdinal("LoanId")),
            CopyId = r.GetInt64(r.GetOrdinal("CopyId")),
            Barcode = r.GetString(r.GetOrdinal("Barcode")),
            BookId = r.GetInt64(r.GetOrdinal("BookId")),
            ISBN13 = r.GetString(r.GetOrdinal("ISBN13")),
            BookTitle = r.GetString(r.GetOrdinal("BookTitle")),
            MemberId = r.GetInt64(r.GetOrdinal("MemberId")),
            MemberCode = r.GetString(r.GetOrdinal("MemberCode")),
            MemberType = r.GetString(r.GetOrdinal("MemberType")),
            StudentId = r.IsDBNull(r.GetOrdinal("StudentId")) ? null : r.GetInt64(r.GetOrdinal("StudentId")),
            FacultyId = r.IsDBNull(r.GetOrdinal("FacultyId")) ? null : r.GetInt64(r.GetOrdinal("FacultyId")),
            MemberName = r.GetString(r.GetOrdinal("MemberName")),
            IssuedAtUtc = r.GetDateTime(r.GetOrdinal("IssuedAtUtc")),
            DueDateUtc = r.GetDateTime(r.GetOrdinal("DueDateUtc")),
            ReturnedAtUtc = r.IsDBNull(r.GetOrdinal("ReturnedAtUtc")) ? null : r.GetDateTime(r.GetOrdinal("ReturnedAtUtc")),
            RenewalCount = r.GetInt32(r.GetOrdinal("RenewalCount")),
            LoanStatus = r.GetString(r.GetOrdinal("LoanStatus")),
            Remarks = r.IsDBNull(r.GetOrdinal("Remarks")) ? null : r.GetString(r.GetOrdinal("Remarks")),
            IsOverdue = r.GetBoolean(r.GetOrdinal("IsOverdue"))
        };

        private static BookReservationDto MapReservation(IDataRecord r) => new()
        {
            ReservationId = r.GetInt64(r.GetOrdinal("ReservationId")),
            BookId = r.GetInt64(r.GetOrdinal("BookId")),
            ISBN13 = r.GetString(r.GetOrdinal("ISBN13")),
            BookTitle = r.GetString(r.GetOrdinal("BookTitle")),
            MemberId = r.GetInt64(r.GetOrdinal("MemberId")),
            MemberCode = r.GetString(r.GetOrdinal("MemberCode")),
            StudentId = r.IsDBNull(r.GetOrdinal("StudentId")) ? null : r.GetInt64(r.GetOrdinal("StudentId")),
            MemberName = r.GetString(r.GetOrdinal("MemberName")),
            ReservedAtUtc = r.GetDateTime(r.GetOrdinal("ReservedAtUtc")),
            ReadyAtUtc = r.IsDBNull(r.GetOrdinal("ReadyAtUtc")) ? null : r.GetDateTime(r.GetOrdinal("ReadyAtUtc")),
            ExpiresAtUtc = r.IsDBNull(r.GetOrdinal("ExpiresAtUtc")) ? null : r.GetDateTime(r.GetOrdinal("ExpiresAtUtc")),
            Status = r.GetString(r.GetOrdinal("Status"))
        };

        private static LibraryFineDto MapFine(IDataRecord r) => new()
        {
            FineId = r.GetInt64(r.GetOrdinal("FineId")),
            LoanId = r.GetInt64(r.GetOrdinal("LoanId")),
            CopyId = r.GetInt64(r.GetOrdinal("CopyId")),
            Barcode = r.GetString(r.GetOrdinal("Barcode")),
            BookTitle = r.GetString(r.GetOrdinal("BookTitle")),
            MemberId = r.GetInt64(r.GetOrdinal("MemberId")),
            MemberCode = r.GetString(r.GetOrdinal("MemberCode")),
            StudentId = r.IsDBNull(r.GetOrdinal("StudentId")) ? null : r.GetInt64(r.GetOrdinal("StudentId")),
            MemberName = r.GetString(r.GetOrdinal("MemberName")),
            FineType = r.GetString(r.GetOrdinal("FineType")),
            FineAmountInr = r.GetDecimal(r.GetOrdinal("FineAmountInr")),
            FineStatus = r.GetString(r.GetOrdinal("FineStatus")),
            FeeDemandId = r.IsDBNull(r.GetOrdinal("FeeDemandId")) ? null : r.GetInt64(r.GetOrdinal("FeeDemandId")),
            FeeSyncStatus = r.GetString(r.GetOrdinal("FeeSyncStatus")),
            WaivedByUserId = r.IsDBNull(r.GetOrdinal("WaivedByUserId")) ? null : r.GetInt64(r.GetOrdinal("WaivedByUserId")),
            WaiveReason = r.IsDBNull(r.GetOrdinal("WaiveReason")) ? null : r.GetString(r.GetOrdinal("WaiveReason")),
            PaidAtUtc = r.IsDBNull(r.GetOrdinal("PaidAtUtc")) ? null : r.GetDateTime(r.GetOrdinal("PaidAtUtc")),
            CreatedAtUtc = r.GetDateTime(r.GetOrdinal("CreatedAtUtc"))
        };
    }
}
