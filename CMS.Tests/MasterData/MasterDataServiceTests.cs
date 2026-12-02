// Author: Anushka
// Date: 2026-12-02
// Purpose: Unit tests for MasterDataService CR #2 lifecycle transitions, validation, and grading overlap guards.

using CMS.Business.Common;
using CMS.Business.MasterData;
using CMS.DataAccess.MasterData;
using CMS.Models.MasterData;
using Moq;
using Xunit;

namespace CMS.Tests.MasterData
{
    public sealed class MasterDataServiceTests
    {
        [Fact]
        public async Task UpsertAcademicYearAsync_RejectsEndDateBeforeStartDate()
        {
            var repoMock = new Mock<IMasterDataRepository>(MockBehavior.Strict);
            var service = new MasterDataService(repoMock.Object);

            var request = new UpsertAcademicYearRequest
            {
                YearCode = "2027-28",
                YearName = "Academic Year 2027-28",
                StartDate = new DateTime(2027, 7, 1),
                EndDate = new DateTime(2027, 6, 30),
                LifecycleState = AcademicYearLifecycleStates.Draft
            };

            await Assert.ThrowsAsync<ArgumentException>(() => service.UpsertAcademicYearAsync(request));
            repoMock.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task TransitionAcademicYearStateAsync_AllowsValidCr2TransitionAndAudits()
        {
            var repoMock = new Mock<IMasterDataRepository>();
            repoMock.Setup(r => r.ListAcademicYearsAsync(null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new AcademicYearDto
                    {
                        AcademicYearId = 2,
                        YearCode = "2027-28",
                        YearName = "Academic Year 2027-28",
                        LifecycleState = AcademicYearLifecycleStates.AdmissionsOpen
                    }
                });
            repoMock.Setup(r => r.UpdateAcademicYearStateAsync(2, It.IsAny<UpdateAcademicYearStateRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            var auditMock = new Mock<IAuditService>();
            var service = new MasterDataService(repoMock.Object, auditService: auditMock.Object);

            var updated = await service.TransitionAcademicYearStateAsync(2, new UpdateAcademicYearStateRequest
            {
                LifecycleState = AcademicYearLifecycleStates.AcademicActive,
                IsCurrentDefault = true
            });

            Assert.Equal(1, updated);
            auditMock.Verify(a => a.WriteAsync(
                It.Is<AuditLogWriteRequest>(x => x.Action == "STATE_CHANGE" && x.EntityName == "mst.AcademicYears" && x.EntityId == "2"),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task TransitionAcademicYearStateAsync_BlocksSkippingDirectlyToArchived()
        {
            var repoMock = new Mock<IMasterDataRepository>();
            repoMock.Setup(r => r.ListAcademicYearsAsync(null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new AcademicYearDto
                    {
                        AcademicYearId = 5,
                        YearCode = "2028-29",
                        LifecycleState = AcademicYearLifecycleStates.Draft
                    }
                });

            var service = new MasterDataService(repoMock.Object);

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.TransitionAcademicYearStateAsync(5, new UpdateAcademicYearStateRequest
                {
                    LifecycleState = AcademicYearLifecycleStates.Archived
                }));
        }

        [Fact]
        public async Task UpsertGradingSchemeEntryAsync_BlocksOverlappingPercentageBand()
        {
            var repoMock = new Mock<IMasterDataRepository>();
            repoMock.Setup(r => r.ListGradingSchemeByRegulationAsync(10, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new GradingSchemeEntryDto
                    {
                        GradingSchemeEntryId = 1,
                        RegulationId = 10,
                        GradeLetter = "O",
                        GradePoint = 10m,
                        MinPercent = 90m,
                        MaxPercent = 100m,
                        IsPassGrade = true
                    }
                });

            var service = new MasterDataService(repoMock.Object);

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.UpsertGradingSchemeEntryAsync(new UpsertGradingSchemeEntryRequest
                {
                    RegulationId = 10,
                    GradeLetter = "A+",
                    GradePoint = 9m,
                    MinPercent = 85m,
                    MaxPercent = 92m,
                    IsPassGrade = true
                }));
        }

        [Fact]
        public async Task UpsertDepartmentAsync_NormalizesCodeToUpperCase()
        {
            var repoMock = new Mock<IMasterDataRepository>();
            repoMock.Setup(r => r.UpsertDepartmentAsync(It.IsAny<UpsertDepartmentRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(7);

            var service = new MasterDataService(repoMock.Object);
            var id = await service.UpsertDepartmentAsync(new UpsertDepartmentRequest
            {
                DepartmentCode = "  cse  ",
                DepartmentName = "  Computer Science and Engineering ",
                ShortName = " cse "
            });

            Assert.Equal(7, id);
            repoMock.Verify(r => r.UpsertDepartmentAsync(
                It.Is<UpsertDepartmentRequest>(d =>
                    d.DepartmentCode == "CSE" &&
                    d.DepartmentName == "Computer Science and Engineering" &&
                    d.ShortName == "CSE"),
                It.IsAny<CancellationToken>()), Times.Once);
        }
    }
}
