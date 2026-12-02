// Author: Anushka
// Date: 2026-12-02
// Purpose: Unit tests for FacultyService domain validation, IDOR checks, leave balance enforcement, payroll Excel export, and anonymous feedback.

using System.Security.Claims;
using ClosedXML.Excel;
using CMS.Business.Common;
using CMS.Business.Faculty;
using CMS.Business.Reporting;
using CMS.DataAccess.Faculty;
using CMS.Models.Common;
using CMS.Models.Faculty;
using Moq;
using Xunit;

namespace CMS.Tests.Faculty
{
    public sealed class FacultyServiceTests
    {
        [Fact]
        public async Task UpsertProfileAsync_NormalizesFieldsAndInitializesLeaveBalancesOnCreate()
        {
            var repoMock = new Mock<IFacultyRepository>();
            repoMock.Setup(r => r.UpsertProfileAsync(It.IsAny<UpsertFacultyProfileRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(42);
            repoMock.Setup(r => r.InitializeLeaveBalancesForFacultyAsync(42, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(5);

            var auditMock = new Mock<IAuditService>();
            var service = new FacultyService(repoMock.Object, new ClosedXmlExcelExporter(), auditService: auditMock.Object);

            var id = await service.UpsertProfileAsync(new UpsertFacultyProfileRequest
            {
                DepartmentId = 1,
                EmployeeCode = "  fac-cse-099 ",
                FirstName = "  Anirban ",
                LastName = " Bose ",
                Email = " Anirban.Bose@VITMKolkata.Edu.In ",
                DateOfJoining = new DateTime(2024, 7, 1),
                Designation = " Assistant Professor ",
                Qualification = " Ph.D. (CSE) ",
                ExperienceYears = 5m,
                MaxWeeklyHours = 18
            });

            Assert.Equal(42, id);
            repoMock.Verify(r => r.UpsertProfileAsync(
                It.Is<UpsertFacultyProfileRequest>(p =>
                    p.EmployeeCode == "FAC-CSE-099" &&
                    p.FirstName == "Anirban" &&
                    p.LastName == "Bose" &&
                    p.Email == "anirban.bose@vitmkolkata.edu.in"),
                It.IsAny<CancellationToken>()), Times.Once);
            repoMock.Verify(r => r.InitializeLeaveBalancesForFacultyAsync(42, null, It.IsAny<CancellationToken>()), Times.Once);
            auditMock.Verify(a => a.WriteAsync(
                It.Is<AuditLogWriteRequest>(x => x.Action == "UPSERT" && x.EntityName == "fac.FacultyProfiles" && x.EntityId == "42"),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task UpsertSubjectAllocationAsync_BlocksOverloadWhenExceedingMaxWeeklyHours()
        {
            var repoMock = new Mock<IFacultyRepository>();
            repoMock.Setup(r => r.GetProfileByIdAsync(10, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FacultyProfileDto
                {
                    FacultyId = 10,
                    DepartmentId = 1,
                    FullName = "Dr. Arindam Chatterjee",
                    MaxWeeklyHours = 14,
                    EmploymentStatus = "Active"
                });
            repoMock.Setup(r => r.ListSubjectAllocationsAsync(10, null, 1, 1, null, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new SubjectAllocationDto { SubjectAllocationId = 100, WeeklyHours = 12m }
                });

            var service = new FacultyService(repoMock.Object, new ClosedXmlExcelExporter());

            await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpsertSubjectAllocationAsync(new UpsertSubjectAllocationRequest
            {
                FacultyId = 10,
                CourseId = 2,
                SectionId = 3,
                AcademicYearId = 1,
                SemesterNumber = 1,
                WeeklyHours = 4m,
                AllowOverload = false
            }));
        }

        [Fact]
        public async Task UpsertSubjectAllocationAsync_BlocksHodCrossDepartmentAllocation()
        {
            var repoMock = new Mock<IFacultyRepository>();
            repoMock.Setup(r => r.GetProfileByIdAsync(20, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FacultyProfileDto
                {
                    FacultyId = 20,
                    DepartmentId = 2,
                    FullName = "Dr. Nandini Mukherjee",
                    MaxWeeklyHours = 14,
                    EmploymentStatus = "Active"
                });

            var userMock = BuildUserMock(userId: 501, role: SecurityConstants.HOD, departmentId: 1, facultyId: 10);
            var service = new FacultyService(repoMock.Object, new ClosedXmlExcelExporter(), userMock.Object);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.UpsertSubjectAllocationAsync(new UpsertSubjectAllocationRequest
            {
                FacultyId = 20,
                CourseId = 2,
                SectionId = 3,
                AcademicYearId = 1,
                SemesterNumber = 1,
                WeeklyHours = 4m
            }));
        }

        [Fact]
        public async Task ApplyLeaveAsync_RejectsInsufficientBalance()
        {
            var repoMock = new Mock<IFacultyRepository>();
            repoMock.Setup(r => r.ListLeaveBalancesAsync(11, 1, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new LeaveBalanceDto
                    {
                        LeaveBalanceId = 1,
                        FacultyId = 11,
                        AcademicYearId = 1,
                        LeaveTypeId = 1,
                        LeaveCode = "CL",
                        AllocatedDays = 12m,
                        UsedDays = 10m,
                        PendingDays = 1m,
                        RemainingDays = 1m
                    }
                });

            var userMock = BuildUserMock(userId: 601, role: SecurityConstants.FACULTY, departmentId: 1, facultyId: 11);
            var service = new FacultyService(repoMock.Object, new ClosedXmlExcelExporter(), userMock.Object);

            await Assert.ThrowsAsync<InvalidOperationException>(() => service.ApplyLeaveAsync(new ApplyFacultyLeaveRequest
            {
                FacultyId = 11,
                AcademicYearId = 1,
                LeaveTypeId = 1,
                FromDate = new DateTime(2026, 11, 20),
                ToDate = new DateTime(2026, 11, 22),
                Reason = "Personal travel"
            }));
        }

        [Fact]
        public async Task ApplyLeaveAsync_BlocksApplyingForAnotherFacultyProfile()
        {
            var repoMock = new Mock<IFacultyRepository>(MockBehavior.Strict);
            var userMock = BuildUserMock(userId: 601, role: SecurityConstants.FACULTY, departmentId: 1, facultyId: 11);
            var service = new FacultyService(repoMock.Object, new ClosedXmlExcelExporter(), userMock.Object);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.ApplyLeaveAsync(new ApplyFacultyLeaveRequest
            {
                FacultyId = 12,
                AcademicYearId = 1,
                LeaveTypeId = 1,
                FromDate = new DateTime(2026, 11, 20),
                ToDate = new DateTime(2026, 11, 20),
                Reason = "Attempting cross-user leave"
            }));
        }

        [Fact]
        public async Task ReviewLeaveAsync_BlocksSelfApprovalAndEnqueuesNotificationOnValidApproval()
        {
            var repoMock = new Mock<IFacultyRepository>();
            repoMock.Setup(r => r.GetLeaveRequestByIdAsync(77, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FacultyLeaveRequestDto
                {
                    LeaveRequestId = 77,
                    FacultyId = 11,
                    DepartmentId = 1,
                    FacultyName = "Prof. Debolina Sen",
                    FacultyEmail = "debolina.sen@vitmkolkata.edu.in",
                    LeaveCode = "CL",
                    FromDate = new DateTime(2026, 11, 25),
                    ToDate = new DateTime(2026, 11, 25),
                    TotalDays = 1m,
                    Status = "Pending"
                });
            repoMock.Setup(r => r.ReviewLeaveRequestAsync(77, "Approved", 501, SecurityConstants.HOD, "Approved for conference", It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            var selfUser = BuildUserMock(userId: 601, role: SecurityConstants.HOD, departmentId: 1, facultyId: 11);
            var selfService = new FacultyService(repoMock.Object, new ClosedXmlExcelExporter(), selfUser.Object);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => selfService.ReviewLeaveAsync(77, new ReviewFacultyLeaveRequest
            {
                NewStatus = "Approved",
                ReviewerRemarks = "Self approve attempt"
            }));

            var hodUser = BuildUserMock(userId: 501, role: SecurityConstants.HOD, departmentId: 1, facultyId: 10);
            var notifyMock = new Mock<INotificationDispatcher>();
            notifyMock.Setup(n => n.EnqueueAsync(It.IsAny<NotificationDispatchRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(9001);

            var hodService = new FacultyService(repoMock.Object, new ClosedXmlExcelExporter(), hodUser.Object, notificationDispatcher: notifyMock.Object);
            var updated = await hodService.ReviewLeaveAsync(77, new ReviewFacultyLeaveRequest
            {
                NewStatus = "Approved",
                ReviewerRemarks = "Approved for conference"
            });

            Assert.Equal(1, updated);
            notifyMock.Verify(n => n.EnqueueAsync(
                It.Is<NotificationDispatchRequest>(r => r.JobType == "FACULTY_LEAVE_DECISION" && r.Recipient == "debolina.sen@vitmkolkata.edu.in"),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ExportMonthlyPayrollExcelAsync_SanitizesFormulaPayloadsAndProducesValidWorkbook()
        {
            var repoMock = new Mock<IFacultyRepository>();
            repoMock.Setup(r => r.GetMonthlyPayrollSummaryAsync(2026, 10, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new FacultyPayrollMonthlyDto
                    {
                        FacultyId = 1,
                        EmployeeCode = "FAC-CSE-001",
                        FacultyName = "=cmd|' /C calc'!A0",
                        DepartmentCode = "CSE",
                        Designation = "Professor",
                        EmploymentType = "Permanent",
                        MonthStart = new DateTime(2026, 10, 1),
                        MonthEnd = new DateTime(2026, 10, 31),
                        TotalCalendarDays = 31,
                        HolidayDays = 2,
                        WorkingDays = 25,
                        PaidLeaveDays = 2m,
                        UnpaidLeaveDays = 1m,
                        PendingLeaveDays = 0m,
                        PayableDays = 30m
                    }
                });

            var service = new FacultyService(repoMock.Object, new ClosedXmlExcelExporter());
            var bytes = await service.ExportMonthlyPayrollExcelAsync(2026, 10);

            Assert.True(bytes.Length > 100);
            Assert.Equal((byte)'P', bytes[0]);
            Assert.Equal((byte)'K', bytes[1]);

            using var ms = new MemoryStream(bytes);
            using var wb = new XLWorkbook(ms);
            var ws = wb.Worksheets.First();
            var nameCell = ws.Cell(4, 2);
            Assert.False(nameCell.HasFormula);
            Assert.Equal(XLDataType.Text, nameCell.DataType);
            Assert.True(nameCell.Style.IncludeQuotePrefix);
            Assert.Equal("=cmd|' /C calc'!A0", nameCell.GetString());
            Assert.Equal(30d, ws.Cell(4, 13).GetDouble());
        }

        [Fact]
        public async Task SubmitFeedbackAsync_ProducesConsistentSha256HashWithoutExposingStudentId()
        {
            string? capturedHash = null;
            var repoMock = new Mock<IFacultyRepository>();
            repoMock.Setup(r => r.SubmitFeedbackAsync(It.IsAny<SubmitFacultyFeedbackRequest>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Callback<SubmitFacultyFeedbackRequest, string, CancellationToken>((_, h, _) => capturedHash = h)
                .ReturnsAsync(301);

            var studentUser = BuildUserMock(userId: 9001, role: SecurityConstants.STUDENT, studentId: 777);
            var service = new FacultyService(repoMock.Object, new ClosedXmlExcelExporter(), studentUser.Object);

            var feedbackId = await service.SubmitFeedbackAsync(new SubmitFacultyFeedbackRequest
            {
                FacultyId = 10,
                CourseId = 5,
                AcademicYearId = 1,
                SemesterNumber = 1,
                TeachingClarityRating = 5,
                PunctualityRating = 5,
                SubjectKnowledgeRating = 5,
                InteractionRating = 4,
                Comments = "Great lecture examples"
            });

            Assert.Equal(301, feedbackId);
            Assert.NotNull(capturedHash);
            Assert.Equal(64, capturedHash.Length);
            Assert.DoesNotContain("777", capturedHash, StringComparison.Ordinal);
        }

        [Fact]
        public async Task GetProfileAndWorkloadAndFeedback_EnforceFacultySelfAndHodDepartmentOwnership()
        {
            var repoMock = new Mock<IFacultyRepository>();
            repoMock.Setup(r => r.GetProfileByIdAsync(11, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FacultyProfileDto { FacultyId = 11, DepartmentId = 1, FullName = "Self Faculty" });
            repoMock.Setup(r => r.GetProfileByIdAsync(22, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FacultyProfileDto { FacultyId = 22, DepartmentId = 2, FullName = "Other Dept Faculty" });
            repoMock.Setup(r => r.GetWorkloadReportAsync(1, null, null, 11, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new FacultyWorkloadItemDto { FacultyId = 11, TotalWeeklyHours = 12m } });
            repoMock.Setup(r => r.GetFeedbackSummaryAsync(11, null, 1, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new FacultyFeedbackSummaryDto { FacultyId = 11, OverallAverageRating = 4.8m } });
            repoMock.Setup(r => r.ListFeedbackCommentsAsync(11, null, 1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new FacultyFeedbackCommentDto { FeedbackId = 1, Comments = "Clear" } });

            var facultyUser = BuildUserMock(userId: 601, role: SecurityConstants.FACULTY, departmentId: 1, facultyId: 11);
            var facultyService = new FacultyService(repoMock.Object, new ClosedXmlExcelExporter(), facultyUser.Object);

            var ownProfile = await facultyService.GetProfileAsync(11);
            Assert.Equal(11, ownProfile.FacultyId);
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => facultyService.GetProfileAsync(22));

            var ownWorkload = await facultyService.GetWorkloadReportAsync(academicYearId: 1);
            Assert.Single(ownWorkload);
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => facultyService.GetWorkloadReportAsync(academicYearId: 1, facultyId: 22));

            var ownSummary = await facultyService.GetFeedbackSummaryAsync(academicYearId: 1);
            Assert.Single(ownSummary);
            var ownComments = await facultyService.ListFeedbackCommentsAsync(11, academicYearId: 1);
            Assert.Single(ownComments);
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => facultyService.ListFeedbackCommentsAsync(22));

            var hodUser = BuildUserMock(userId: 501, role: SecurityConstants.HOD, departmentId: 1, facultyId: 10);
            var hodService = new FacultyService(repoMock.Object, new ClosedXmlExcelExporter(), hodUser.Object);
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => hodService.GetProfileAsync(22));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => hodService.GetMonthlyPayrollSummaryAsync(2026, 10, departmentId: 2));
        }

        [Fact]
        public async Task UpsertLeaveBalanceAndType_ValidateAndAudit()
        {
            var repoMock = new Mock<IFacultyRepository>();
            repoMock.Setup(r => r.UpsertLeaveTypeAsync(It.IsAny<UpsertLeaveTypeRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(6);
            repoMock.Setup(r => r.UpsertLeaveBalanceAsync(It.IsAny<UpsertLeaveBalanceRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(9);

            var auditMock = new Mock<IAuditService>();
            var service = new FacultyService(repoMock.Object, new ClosedXmlExcelExporter(), auditService: auditMock.Object);

            var ltId = await service.UpsertLeaveTypeAsync(new UpsertLeaveTypeRequest
            {
                LeaveCode = " sl ",
                LeaveName = " Sick Leave ",
                DefaultAnnualQuota = 10m,
                MaxConsecutiveDays = 15
            });
            Assert.Equal(6, ltId);

            var lbId = await service.UpsertLeaveBalanceAsync(new UpsertLeaveBalanceRequest
            {
                FacultyId = 11,
                AcademicYearId = 1,
                LeaveTypeId = 6,
                AllocatedDays = 10m,
                CarriedForwardDays = 2m
            });
            Assert.Equal(9, lbId);

            await Assert.ThrowsAsync<ArgumentException>(() => service.UpsertLeaveBalanceAsync(new UpsertLeaveBalanceRequest
            {
                FacultyId = 11,
                AcademicYearId = 1,
                LeaveTypeId = 6,
                AllocatedDays = -1m
            }));
        }

        private static Mock<ICurrentUserContext> BuildUserMock(
            long userId,
            string role,
            long? departmentId = null,
            long? facultyId = null,
            long? studentId = null)
        {
            var mock = new Mock<ICurrentUserContext>();
            mock.SetupGet(u => u.IsAuthenticated).Returns(true);
            mock.SetupGet(u => u.UserId).Returns(userId);
            mock.SetupGet(u => u.Username).Returns($"user.{userId}");
            mock.SetupGet(u => u.RoleCodes).Returns(new[] { role });
            mock.SetupGet(u => u.DepartmentId).Returns(departmentId);
            mock.SetupGet(u => u.FacultyId).Returns(facultyId);
            mock.SetupGet(u => u.StudentId).Returns(studentId);
            mock.Setup(u => u.IsInRole(It.IsAny<string>()))
                .Returns((string r) => string.Equals(r, role, StringComparison.OrdinalIgnoreCase));
            mock.Setup(u => u.HasAnyRole(It.IsAny<string[]>()))
                .Returns((string[] roles) => roles.Any(r => string.Equals(r, role, StringComparison.OrdinalIgnoreCase)));
            return mock;
        }
    }
}
