// Author: Anushka
// Date: 2026-12-03
// Purpose: Unit tests for LibraryService covering issue/return fee sync, reservation promotion notification, renewal caps, and student IDOR checks.

using CMS.Business.Common;
using CMS.Business.Library;
using CMS.DataAccess.Library;
using CMS.Models.Common;
using CMS.Models.Library;
using Moq;
using Xunit;

namespace CMS.Tests.Library
{
    public sealed class LibraryServiceTests
    {
        [Fact]
        public async Task ReturnLoan_SyncsFineViaFeeDemandIssuerAndNotifiesPromotedHold()
        {
            var repo = new Mock<ILibraryRepository>();
            var exporter = new Mock<IExcelExporter>();
            var notify = new Mock<INotificationDispatcher>();
            var audit = new Mock<IAuditService>();
            var feeIssuer = new Mock<IFeeDemandIssuer>();
            var librarian = CreateUser(201, SecurityConstants.LIBRARIAN);

            repo.Setup(r => r.ReturnLoanAsync(55, 201, It.IsAny<ReturnBookRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ReturnBookResultDto
                {
                    ResultCode = 0,
                    ResultMessage = "Returned",
                    FineId = 71,
                    FineAmountInr = 25.00m,
                    PromotedReservationId = 90,
                    PromotedEmail = "priya@vitmkolkata.edu.in",
                    BookTitle = "Introduction to Algorithms"
                });

            repo.Setup(r => r.ListLoansAsync(null, null, null, false, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new BookLoanDto { LoanId = 55, StudentId = 1001, BookTitle = "Introduction to Algorithms" }
                });

            feeIssuer.Setup(f => f.CreateDemandFromServiceAsync(It.Is<ServiceFeeDemandRequest>(d => d.SourceModule == "Library" && d.AmountInr == 25.00m), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ServiceFeeDemandResult { DemandId = 9001, DemandNo = "DEM-LIB-9001" });

            notify.Setup(n => n.EnqueueAsync(It.IsAny<NotificationDispatchRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(1L);

            var service = new LibraryService(repo.Object, exporter.Object, librarian.Object, audit.Object, notify.Object, feeIssuer.Object);
            var result = await service.ReturnLoanAsync(55, new ReturnBookRequest());

            Assert.Equal(25.00m, result.FineAmountInr);
            repo.Verify(r => r.UpdateFineStatusAsync(71, "Pending", 201, null, 9001, "Synced", It.IsAny<CancellationToken>()), Times.Once);
            notify.Verify(n => n.EnqueueAsync(It.Is<NotificationDispatchRequest>(d => d.JobType == "LIB_RESERVATION_READY" && d.Recipient == "priya@vitmkolkata.edu.in"), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task IssueLoan_WhenDomainConflict_ThrowsInvalidOperationException()
        {
            var repo = new Mock<ILibraryRepository>();
            var exporter = new Mock<IExcelExporter>();
            var librarian = CreateUser(201, SecurityConstants.LIBRARIAN);

            repo.Setup(r => r.IssueLoanAsync(It.IsAny<IssueBookRequest>(), 201, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new IssueBookResultDto { ResultCode = -4, ResultMessage = "Member has reached maximum borrowing limit." });

            var service = new LibraryService(repo.Object, exporter.Object, librarian.Object);
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.IssueLoanAsync(new IssueBookRequest { MemberId = 1, Barcode = "LIB-BC-1002" }));
        }

        [Fact]
        public async Task Student_BlockedFromMutatingCatalogueOrAccessingOtherStudentFines()
        {
            var repo = new Mock<ILibraryRepository>();
            var exporter = new Mock<IExcelExporter>();
            var student = CreateUser(301, SecurityConstants.STUDENT, studentId: 1001);

            var service = new LibraryService(repo.Object, exporter.Object, student.Object);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                service.UpsertBookAsync(new UpsertBookRequest { ISBN13 = "9781", Title = "Test", Authors = "Auth" }));

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                service.ListFinesAsync(studentId: 1002));
        }

        [Fact]
        public async Task Faculty_WithoutLinkedFacultyProfile_ThrowsUnauthorizedInsteadOfListingAllMembers()
        {
            var repo = new Mock<ILibraryRepository>();
            var exporter = new Mock<IExcelExporter>();
            var unlinkedFaculty = CreateUser(401, SecurityConstants.FACULTY, studentId: null, facultyId: null);

            var service = new LibraryService(repo.Object, exporter.Object, unlinkedFaculty.Object);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.ListMembersAsync());
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.ListLoansAsync());
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.ListReservationsAsync());
        }

        private static Mock<ICurrentUserContext> CreateUser(long userId, string role, long? studentId = null, long? facultyId = null)
        {
            var mock = new Mock<ICurrentUserContext>();
            mock.SetupGet(c => c.IsAuthenticated).Returns(true);
            mock.SetupGet(c => c.UserId).Returns(userId);
            mock.SetupGet(c => c.RoleCodes).Returns(new[] { role });
            mock.SetupGet(c => c.StudentId).Returns(studentId);
            mock.SetupGet(c => c.FacultyId).Returns(facultyId);
            mock.SetupGet(c => c.WardStudentIds).Returns(Array.Empty<long>());
            mock.Setup(c => c.IsInRole(It.IsAny<string>())).Returns<string>(r => string.Equals(r, role, StringComparison.OrdinalIgnoreCase));
            mock.Setup(c => c.HasAnyRole(It.IsAny<string[]>())).Returns<string[]>(roles => roles.Any(r => string.Equals(r, role, StringComparison.OrdinalIgnoreCase)));
            return mock;
        }
    }
}
