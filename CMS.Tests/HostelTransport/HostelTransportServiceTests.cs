// Author: Anushka
// Date: 2026-12-03
// Purpose: Unit tests for HostelTransportService covering bed/seat capacity conflicts, monthly fee charge sync, and student/parent IDOR checks.

using CMS.Business.Common;
using CMS.Business.HostelTransport;
using CMS.DataAccess.HostelTransport;
using CMS.Models.Common;
using CMS.Models.HostelTransport;
using Moq;
using Xunit;

namespace CMS.Tests.HostelTransport
{
    public sealed class HostelTransportServiceTests
    {
        [Fact]
        public async Task AssignTransportPass_SyncsTermFeeToFeeDemandIssuer()
        {
            var repo = new Mock<IHostelTransportRepository>();
            var feeIssuer = new Mock<IFeeDemandIssuer>();
            var audit = new Mock<IAuditService>();
            var warden = CreateUser(401, SecurityConstants.WARDEN);

            repo.Setup(r => r.AssignTransportPassAsync(It.IsAny<AssignTransportPassRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new TransportAllocationResultDto { ResultCode = 0, TransportAllocationId = 301, TermFeeInr = 10000.00m });

            feeIssuer.Setup(f => f.CreateDemandFromServiceAsync(It.Is<ServiceFeeDemandRequest>(d => d.SourceModule == "Transport" && d.AmountInr == 10000.00m), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ServiceFeeDemandResult { DemandId = 8001, DemandNo = "DEM-TRN-8001" });

            var service = new HostelTransportService(repo.Object, warden.Object, audit.Object, feeIssuer.Object);
            var res = await service.AssignTransportPassAsync(new AssignTransportPassRequest
            {
                RouteId = 1,
                StopId = 1,
                VehicleId = 1,
                AcademicYearId = 1,
                StudentId = 1004,
                EnrolmentNo = "VITM26CSE004",
                StudentName = "Sneha Mukherjee"
            });

            Assert.Equal(301L, res.TransportAllocationId);
            feeIssuer.Verify(f => f.CreateDemandFromServiceAsync(It.IsAny<ServiceFeeDemandRequest>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task AllocateHostelBed_WhenRoomFull_ThrowsInvalidOperationException()
        {
            var repo = new Mock<IHostelTransportRepository>();
            var warden = CreateUser(401, SecurityConstants.WARDEN);

            repo.Setup(r => r.AllocateHostelBedAsync(It.IsAny<AllocateHostelBedRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new HostelAllocationResultDto { ResultCode = -2, ResultMessage = "Selected hostel room has no remaining bed capacity." });

            var service = new HostelTransportService(repo.Object, warden.Object);
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.AllocateHostelBedAsync(new AllocateHostelBedRequest { RoomId = 1, AcademicYearId = 1, StudentId = 1005, EnrolmentNo = "VITM26CSE005", StudentName = "Anirban Ghosh" }));
        }

        [Fact]
        public async Task Student_BlockedFromOtherStudentHostelRecordsAndAllocations()
        {
            var repo = new Mock<IHostelTransportRepository>();
            var student = CreateUser(402, SecurityConstants.STUDENT, studentId: 1001);
            var service = new HostelTransportService(repo.Object, student.Object);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.ListHostelAllocationsAsync(studentId: 1002));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.AllocateHostelBedAsync(new AllocateHostelBedRequest { RoomId = 1, AcademicYearId = 1, StudentId = 1001, EnrolmentNo = "E1", StudentName = "S1" }));
        }

        private static Mock<ICurrentUserContext> CreateUser(long userId, string role, long? studentId = null)
        {
            var mock = new Mock<ICurrentUserContext>();
            mock.SetupGet(c => c.IsAuthenticated).Returns(true);
            mock.SetupGet(c => c.UserId).Returns(userId);
            mock.SetupGet(c => c.RoleCodes).Returns(new[] { role });
            mock.SetupGet(c => c.StudentId).Returns(studentId);
            mock.SetupGet(c => c.WardStudentIds).Returns(Array.Empty<long>());
            mock.Setup(c => c.IsInRole(It.IsAny<string>())).Returns<string>(r => string.Equals(r, role, StringComparison.OrdinalIgnoreCase));
            mock.Setup(c => c.HasAnyRole(It.IsAny<string[]>())).Returns<string[]>(roles => roles.Any(r => string.Equals(r, role, StringComparison.OrdinalIgnoreCase)));
            return mock;
        }
    }
}
