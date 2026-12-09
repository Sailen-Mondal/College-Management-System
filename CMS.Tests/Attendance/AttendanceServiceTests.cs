// Author: Anushka
// Date: 2026-12-03
// Purpose: Unit tests for AttendanceService covering 168h cooldown alerts, edit-window expiry & HOD override, biometric debounce, and RBAC/IDOR checks.

using System.Text;
using CMS.Business.Attendance;
using CMS.Business.Common;
using CMS.DataAccess.Attendance;
using CMS.DataAccess.Timetable;
using CMS.Models.Attendance;
using CMS.Models.Common;
using CMS.Models.Timetable;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace CMS.Tests.Attendance
{
    public sealed class AttendanceServiceTests
    {
        [Fact]
        public async Task CapturePeriodAttendance_DispatchesShortageAlertOnceWithin168hCooldown()
        {
            var attRepo = new Mock<IAttendanceRepository>();
            var ttRepo = new Mock<ITimetableRepository>();
            var exporter = new Mock<IExcelExporter>();
            var dispatcher = new Mock<INotificationDispatcher>();
            var audit = new Mock<IAuditService>();
            var currentUser = CreateCurrentUser(10, "FACULTY", facultyId: 5, departmentId: 1);

            ttRepo.Setup(r => r.GetEntryByIdAsync(101, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new TimetableEntryDto
                {
                    TimetableEntryId = 101,
                    AcademicYearId = 1,
                    SectionId = 2,
                    CourseId = 3,
                    FacultyId = 5,
                    DepartmentId = 1,
                    IsActive = true
                });

            attRepo.Setup(r => r.ListSessionsAsync(1, 2, 3, 5, It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<AttendanceSessionSummaryDto>());

            attRepo.Setup(r => r.SaveSessionMarkingsAsync(
                    101,
                    It.IsAny<DateTime>(),
                    It.IsAny<DateTime>(),
                    10,
                    false,
                    null,
                    It.IsAny<IReadOnlyList<StudentAttendanceMarkInput>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(888L);

            attRepo.Setup(r => r.ListStudentPercentagesAsync(1, 2, 3, null, 75.00m, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new StudentSubjectAttendanceDto
                    {
                        AcademicYearId = 1,
                        SectionId = 2,
                        CourseId = 3,
                        CourseCode = "CS101",
                        StudentId = 1004,
                        EnrolmentNo = "VITM26CSE004",
                        StudentName = "Sneha Mukherjee",
                        ParentMobile = "+919830021004",
                        AttendancePercent = 50.00m
                    }
                });

            attRepo.SetupSequence(r => r.TryRecordAlertWithCooldownAsync(
                    1, 1004, 3, 50.00m, 75.00m, "SMS", "+919830021004", 168, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true)
                .ReturnsAsync(false);

            dispatcher.Setup(d => d.EnqueueAsync(It.IsAny<NotificationDispatchRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(77L);

            var service = new AttendanceService(
                attRepo.Object,
                ttRepo.Object,
                exporter.Object,
                currentUser.Object,
                audit.Object,
                dispatcher.Object,
                Options.Create(new AttendanceOptions()));

            var req = new CapturePeriodAttendanceRequest
            {
                TimetableEntryId = 101,
                AttendanceDate = new DateTime(2026, 9, 10),
                Markings = new List<StudentAttendanceMarkInput>
                {
                    new StudentAttendanceMarkInput { StudentId = 1004, EnrolmentNo = "VITM26CSE004", StudentName = "Sneha Mukherjee", Status = "A" }
                }
            };

            var firstResult = await service.CapturePeriodAttendanceAsync(req);
            var secondResult = await service.CapturePeriodAttendanceAsync(req);

            Assert.Equal(888L, firstResult.SessionId);
            Assert.Equal(1, firstResult.AlertsDispatchedCount);
            Assert.Equal(0, secondResult.AlertsDispatchedCount);
            dispatcher.Verify(d => d.EnqueueAsync(It.Is<NotificationDispatchRequest>(n => n.JobType == "ATT_LOW_ATTENDANCE_ALERT" && n.Channel == "SMS"), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CapturePeriodAttendance_ExpiredEditWindowRequiresHodOverride()
        {
            var attRepo = new Mock<IAttendanceRepository>();
            var ttRepo = new Mock<ITimetableRepository>();
            var exporter = new Mock<IExcelExporter>();
            var audit = new Mock<IAuditService>();

            ttRepo.Setup(r => r.GetEntryByIdAsync(101, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new TimetableEntryDto
                {
                    TimetableEntryId = 101,
                    AcademicYearId = 1,
                    SectionId = 2,
                    CourseId = 3,
                    FacultyId = 5,
                    DepartmentId = 1,
                    IsActive = true
                });

            attRepo.Setup(r => r.ListSessionsAsync(1, 2, 3, 5, It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new AttendanceSessionSummaryDto
                    {
                        SessionId = 55,
                        TimetableEntryId = 101,
                        EditWindowExpiresAtUtc = DateTime.UtcNow.AddHours(-2),
                        IsLocked = false
                    }
                });

            attRepo.Setup(r => r.SaveSessionMarkingsAsync(
                    It.IsAny<long>(),
                    It.IsAny<DateTime>(),
                    It.IsAny<DateTime>(),
                    It.IsAny<long?>(),
                    true,
                    "Approved medical correction",
                    It.IsAny<IReadOnlyList<StudentAttendanceMarkInput>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(55L);

            attRepo.Setup(r => r.ListStudentPercentagesAsync(It.IsAny<long?>(), It.IsAny<long?>(), It.IsAny<long?>(), It.IsAny<long?>(), It.IsAny<decimal?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<StudentSubjectAttendanceDto>());

            var req = new CapturePeriodAttendanceRequest
            {
                TimetableEntryId = 101,
                AttendanceDate = new DateTime(2026, 9, 10),
                Markings = new List<StudentAttendanceMarkInput>
                {
                    new StudentAttendanceMarkInput { StudentId = 1001, EnrolmentNo = "VITM26CSE001", StudentName = "Rahul Sharma", Status = "P" }
                }
            };

            var facultyUser = CreateCurrentUser(11, SecurityConstants.FACULTY, facultyId: 5, departmentId: 1);
            var facultyService = new AttendanceService(attRepo.Object, ttRepo.Object, exporter.Object, facultyUser.Object);
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => facultyService.CapturePeriodAttendanceAsync(req));

            var hodUser = CreateCurrentUser(12, SecurityConstants.HOD, departmentId: 1);
            var hodService = new AttendanceService(attRepo.Object, ttRepo.Object, exporter.Object, hodUser.Object, audit.Object);
            await Assert.ThrowsAsync<InvalidOperationException>(() => hodService.CapturePeriodAttendanceAsync(req));

            req.IsHodOverride = true;
            req.OverrideReason = "Approved medical correction";
            var overrideResult = await hodService.CapturePeriodAttendanceAsync(req);

            Assert.Equal(55L, overrideResult.SessionId);
            audit.Verify(a => a.WriteAsync(It.Is<AuditLogWriteRequest>(log => log.Action == "OVERRIDE_ATTENDANCE"), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CapturePeriodAttendance_FacultyOtherThanAssigned_ThrowsUnauthorized()
        {
            var attRepo = new Mock<IAttendanceRepository>();
            var ttRepo = new Mock<ITimetableRepository>();
            var exporter = new Mock<IExcelExporter>();
            var currentUser = CreateCurrentUser(15, SecurityConstants.FACULTY, facultyId: 99, departmentId: 1);

            ttRepo.Setup(r => r.GetEntryByIdAsync(101, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new TimetableEntryDto
                {
                    TimetableEntryId = 101,
                    AcademicYearId = 1,
                    SectionId = 2,
                    CourseId = 3,
                    FacultyId = 5,
                    DepartmentId = 1,
                    IsActive = true
                });

            var service = new AttendanceService(attRepo.Object, ttRepo.Object, exporter.Object, currentUser.Object);
            var req = new CapturePeriodAttendanceRequest
            {
                TimetableEntryId = 101,
                AttendanceDate = DateTime.UtcNow.Date,
                Markings = new List<StudentAttendanceMarkInput>
                {
                    new StudentAttendanceMarkInput { StudentId = 1001, EnrolmentNo = "VITM26CSE001", StudentName = "Rahul Sharma", Status = "P" }
                }
            };

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.CapturePeriodAttendanceAsync(req));
        }

        [Fact]
        public async Task ListStudentPercentages_StudentCrossQuery_ThrowsUnauthorized()
        {
            var attRepo = new Mock<IAttendanceRepository>();
            var ttRepo = new Mock<ITimetableRepository>();
            var exporter = new Mock<IExcelExporter>();
            var studentUser = CreateCurrentUser(20, SecurityConstants.STUDENT, studentId: 1001);

            var service = new AttendanceService(attRepo.Object, ttRepo.Object, exporter.Object, studentUser.Object);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                service.ListStudentPercentagesAsync(academicYearId: 1, studentId: 1002));
        }

        [Fact]
        public async Task ImportBiometricCsv_Applies60SecondDebounceAndCountsResults()
        {
            var attRepo = new Mock<IAttendanceRepository>();
            var ttRepo = new Mock<ITimetableRepository>();
            var exporter = new Mock<IExcelExporter>();
            var adminUser = CreateCurrentUser(1, SecurityConstants.REGISTRAR);

            attRepo.SetupSequence(r => r.InsertBiometricPunchWithDebounceAsync(
                    It.IsAny<BiometricPunchInput>(), "CSV", 60, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true)
                .ReturnsAsync(false);

            var csv = "EmployeeCode,DeviceId,PunchTimeUtc,Direction\nFAC-CSE-001,GATE-1,2026-09-10T03:45:00Z,IN\nFAC-CSE-001,GATE-1,2026-09-10T03:45:25Z,IN\n";
            await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));

            var service = new AttendanceService(attRepo.Object, ttRepo.Object, exporter.Object, adminUser.Object);
            var result = await service.ImportBiometricCsvAsync(stream);

            Assert.Equal(2, result.TotalReceived);
            Assert.Equal(1, result.InsertedCount);
            Assert.Equal(1, result.DebouncedCount);
        }

        [Fact]
        public async Task AttendanceService_BlocksAccountantFromPercentages_AndAllowsAssignedSubstituteCapture()
        {
            var attRepo = new Mock<IAttendanceRepository>();
            var ttRepo = new Mock<ITimetableRepository>();
            var exporter = new Mock<IExcelExporter>();
            var subDate = new DateTime(2026, 9, 10);

            var accountant = CreateCurrentUser(20, SecurityConstants.ACCOUNTANT);
            var accService = new AttendanceService(attRepo.Object, ttRepo.Object, exporter.Object, accountant.Object);
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => accService.ListStudentPercentagesAsync());

            ttRepo.Setup(r => r.GetEntryByIdAsync(101, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new TimetableEntryDto { TimetableEntryId = 101, AcademicYearId = 1, SectionId = 2, CourseId = 3, FacultyId = 5, DepartmentId = 1, IsActive = true });
            ttRepo.Setup(r => r.ListSubstitutesAsync(1, null, null, 9, subDate, subDate, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new TimetableSubstituteDto { TimetableEntryId = 101, SubstituteFacultyId = 9, SubstitutionDate = subDate, Status = "Confirmed" } });
            attRepo.Setup(r => r.ListSessionsAsync(1, 2, 3, 5, subDate, subDate, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<AttendanceSessionSummaryDto>());
            attRepo.Setup(r => r.SaveSessionMarkingsAsync(101, subDate, It.IsAny<DateTime>(), 21, false, null, It.IsAny<IReadOnlyList<StudentAttendanceMarkInput>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(999L);
            attRepo.Setup(r => r.ListStudentPercentagesAsync(1, 2, 3, null, 75.00m, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<StudentSubjectAttendanceDto>());

            var subFaculty = CreateCurrentUser(21, SecurityConstants.FACULTY, facultyId: 9, departmentId: 1);
            var subService = new AttendanceService(attRepo.Object, ttRepo.Object, exporter.Object, subFaculty.Object);
            var res = await subService.CapturePeriodAttendanceAsync(new CapturePeriodAttendanceRequest
            {
                TimetableEntryId = 101,
                AttendanceDate = subDate,
                Markings = new List<StudentAttendanceMarkInput>
                {
                    new StudentAttendanceMarkInput { StudentId = 1001, EnrolmentNo = "VITM26CSE001", StudentName = "Rahul Sharma", Status = "P" }
                }
            });

            Assert.Equal(999L, res.SessionId);
        }

        private static Mock<ICurrentUserContext> CreateCurrentUser(
            long userId,
            string role,
            long? departmentId = null,
            long? facultyId = null,
            long? studentId = null)
        {
            var mock = new Mock<ICurrentUserContext>();
            mock.SetupGet(c => c.IsAuthenticated).Returns(true);
            mock.SetupGet(c => c.UserId).Returns(userId);
            mock.SetupGet(c => c.Username).Returns($"user.{userId}");
            mock.SetupGet(c => c.RoleCodes).Returns(new[] { role });
            mock.SetupGet(c => c.DepartmentId).Returns(departmentId);
            mock.SetupGet(c => c.FacultyId).Returns(facultyId);
            mock.SetupGet(c => c.StudentId).Returns(studentId);
            mock.SetupGet(c => c.WardStudentIds).Returns(Array.Empty<long>());
            mock.Setup(c => c.IsInRole(It.IsAny<string>())).Returns<string>(r => string.Equals(r, role, StringComparison.OrdinalIgnoreCase));
            mock.Setup(c => c.HasAnyRole(It.IsAny<string[]>())).Returns<string[]>(roles => roles.Any(r => string.Equals(r, role, StringComparison.OrdinalIgnoreCase)));
            return mock;
        }
    }
}
