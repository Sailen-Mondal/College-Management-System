// Author: Anushka
// Date: 2026-12-03
// Purpose: LocalDB integration tests verifying seeded Library catalogue, atomic issue/overdue fine/reservation promotion lifecycle against CMS_Dev.

using CMS.DataAccess.Core;
using CMS.DataAccess.Library;
using CMS.Models.Library;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using Xunit;

namespace CMS.Tests.Library
{
    public sealed class LibraryRepositoryIntegrationTests
    {
        private const string LocalDbConnectionString =
            "Server=(localdb)\\MSSQLLocalDB;Database=CMS_Dev;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=True;";

        [Fact]
        public async Task SeededLibraryData_AndAtomicCirculationFineLifecycle_WorkEndToEnd()
        {
            var sqlHelper = new SqlHelper(Options.Create(new DatabaseOptions { DefaultConnection = LocalDbConnectionString }));
            var repo = new SqlLibraryRepository(sqlHelper);

            var books = await repo.ListBooksAsync(searchTerm: "Algorithms");
            Assert.Contains(books, b => b.ISBN13 == "9780262046305");

            var policies = await repo.ListPoliciesAsync();
            Assert.Contains(policies, p => p.MemberType == "Student" && p.FinePerDayInr == 5.00m);

            var tempIsbn = "979000" + Guid.NewGuid().ToString("N")[..7];
            var tempBarcode = "IT-BC-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
            long? bookId = null;
            long? copyId = null;
            long? loanId = null;
            long? fineId = null;
            long? resId = null;

            try
            {
                bookId = await repo.UpsertBookAsync(new UpsertBookRequest
                {
                    ISBN13 = tempIsbn,
                    Title = "Integration Test Systems Book",
                    Authors = "Test Author",
                    Category = "Testing",
                    ReplacementCostInr = 800.00m
                });

                copyId = await repo.UpsertCopyAsync(new UpsertBookCopyRequest
                {
                    BookId = bookId.Value,
                    Barcode = tempBarcode,
                    AccessionNo = "IT-ACC-" + tempBarcode
                });

                var rahul = (await repo.ListMembersAsync(searchTerm: "LIB-STU-1001")).First();
                var priya = (await repo.ListMembersAsync(searchTerm: "LIB-STU-1002")).First();

                var issueRes = await repo.IssueLoanAsync(
                    new IssueBookRequest { MemberId = rahul.MemberId, Barcode = tempBarcode },
                    issuedByUserId: 1,
                    issuedAtUtc: DateTime.UtcNow.AddDays(-17));

                Assert.Equal(0, issueRes.ResultCode);
                loanId = issueRes.LoanId;

                var reserveRes = await repo.CreateReservationAsync(bookId.Value, priya.MemberId);
                Assert.Equal(0, reserveRes.ResultCode);
                resId = reserveRes.ReservationId;

                var returnRes = await repo.ReturnLoanAsync(loanId!.Value, returnedByUserId: 1, new ReturnBookRequest { ReturnedAtUtc = DateTime.UtcNow });
                Assert.Equal(0, returnRes.ResultCode);
                Assert.True(returnRes.FineAmountInr >= 10.00m);
                Assert.Equal(resId, returnRes.PromotedReservationId);
                fineId = returnRes.FineId;
            }
            finally
            {
                await using var conn = new SqlConnection(LocalDbConnectionString);
                await conn.OpenAsync();
                await using var cmd = new SqlCommand(
                    @"DELETE FROM [lib].[LibraryFines] WHERE [FineId] = @FineId;
                      DELETE FROM [lib].[BookReservations] WHERE [ReservationId] = @ResId;
                      DELETE FROM [lib].[BookLoans] WHERE [LoanId] = @LoanId;
                      DELETE FROM [lib].[BookCopies] WHERE [CopyId] = @CopyId;
                      DELETE FROM [lib].[Books] WHERE [BookId] = @BookId;", conn);
                cmd.Parameters.AddWithValue("@FineId", (object?)fineId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@ResId", (object?)resId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@LoanId", (object?)loanId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@CopyId", (object?)copyId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@BookId", (object?)bookId ?? DBNull.Value);
                await cmd.ExecuteNonQueryAsync();
            }
        }
    }
}
