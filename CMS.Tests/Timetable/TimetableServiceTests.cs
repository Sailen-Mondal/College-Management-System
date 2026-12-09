// Author: Anushka
// Date: 2026-12-02
// Purpose: Unit tests for TimetableService covering 4-way clash detection, Lab Batch A/B/C splits, open-elective cohorts, substitute leave/slot checks, and PDF rendering.

using System.Text;
using CMS.Business.Common;
using CMS.Business.Reporting;
using CMS.Business.Timetable;
using CMS.DataAccess.Faculty;
using CMS.DataAccess.Timetable;
using CMS.Models.Common;
using CMS.Models.Faculty;
using CMS.Models.Timetable;
using Moq;
using Xunit;

namespace CMS.Tests.Timetable
{
    public sealed class TimetableServiceTests
    {
        [Fact]
        public async Task CheckClashesAsync_DetectsAllFourClashDimensionsSimultaneously()
        {
            var repoMock = new Mock<ITimetableRepository>();
            repoMock.Setup(r => r.ListPeriodSlotsAsync(1, null, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { BuildTeachingSlot(10, "P1", new TimeSpan(9, 30, 0), new TimeSpan(10, 25, 0)) });

            repoMock.Setup(r => r.ListEntriesAsync(1, null, null, null, null, null, 1, null, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new TimetableEntryDto
                    {
                        TimetableEntryId = 100,
                        AcademicYearId = 1,
                        SemesterNumber = 1,
                        DayOfWeek = 1,
                        PeriodSlotId = 10,
                        SlotCode = "P1",
                        StartTime = new TimeSpan(9, 30, 0),
                        EndTime = new TimeSpan(10, 25, 0),
                        SectionId = 1,
                        ProgramCode = "BTECH-CSE",
                        SectionCode = "A",
                        CourseId = 1,
                        CourseCode = "CS101",
                        FacultyId = 5,
                        FacultyName = "Dr. Arindam Chatterjee",
                        RoomId = 20,
                        RoomCode = "AB1-201",
                        LabBatchCode = "ALL",
                        ElectiveGroupCode = "OE-SEM1-COMP",
                        IsActive = true
                    }
                });

            var facRepoMock = new Mock<IFacultyRepository>();
            var service = new TimetableService(repoMock.Object, facRepoMock.Object, new QuestPdfDocumentRenderer());

            var result = await service.CheckClashesAsync(new UpsertTimetableEntryRequest
            {
                AcademicYearId = 1,
                SemesterNumber = 1,
                SectionId = 1,
                CourseId = 2,
                FacultyId = 5,
                RoomId = 20,
                PeriodSlotId = 10,
                DayOfWeek = 1,
                SessionType = "Lab",
                LabBatchCode = "A",
                ElectiveGroupCode = "oe-sem1-comp"
            });

            Assert.True(result.HasClashes);
            Assert.Equal(4, result.Clashes.Count);
            Assert.Contains(result.Clashes, c => c.ClashType == TimetableEntityConstants.ClashFaculty);
            Assert.Contains(result.Clashes, c => c.ClashType == TimetableEntityConstants.ClashRoom);
            Assert.Contains(result.Clashes, c => c.ClashType == TimetableEntityConstants.ClashSectionBatch);
            Assert.Contains(result.Clashes, c => c.ClashType == TimetableEntityConstants.ClashElectiveCohort);
        }

        [Fact]
        public async Task UpsertEntryAsync_AllowsDistinctLabBatchesABCInSameSectionAndSlot()
        {
            var repoMock = new Mock<ITimetableRepository>();
            repoMock.Setup(r => r.ListPeriodSlotsAsync(1, null, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { BuildTeachingSlot(10, "P2", new TimeSpan(10, 25, 0), new TimeSpan(11, 20, 0)) });
            repoMock.Setup(r => r.ListRoomsAsync(null, null, null, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new RoomDto { RoomId = 22, RoomCode = "CSE-LAB-2", IsActive = true } });
            repoMock.Setup(r => r.GetSectionLookupAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new SectionLookupDto { SectionId = 1, AcademicYearId = 1, DepartmentId = 1, ProgramCode = "BTECH-CSE", SectionCode = "A", IsActive = true });
            repoMock.Setup(r => r.ListEntriesAsync(1, null, null, null, null, null, 1, null, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new TimetableEntryDto
                    {
                        TimetableEntryId = 201,
                        AcademicYearId = 1,
                        SemesterNumber = 1,
                        DayOfWeek = 1,
                        PeriodSlotId = 10,
                        SlotCode = "P2",
                        StartTime = new TimeSpan(10, 25, 0),
                        EndTime = new TimeSpan(11, 20, 0),
                        SectionId = 1,
                        ProgramCode = "BTECH-CSE",
                        SectionCode = "A",
                        CourseId = 2,
                        CourseCode = "CS191",
                        FacultyId = 3,
                        FacultyName = "Mr. Subhankar Roy",
                        RoomId = 21,
                        RoomCode = "CSE-LAB-1",
                        LabBatchCode = "A",
                        IsActive = true
                    }
                });
            repoMock.Setup(r => r.UpsertEntryAsync(It.IsAny<UpsertTimetableEntryRequest>(), It.IsAny<long?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(202);

            var facRepoMock = new Mock<IFacultyRepository>();
            facRepoMock.Setup(f => f.GetProfileByIdAsync(4, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FacultyProfileDto { FacultyId = 4, DepartmentId = 1, FullName = "Dr. Nandini Mukherjee", EmploymentStatus = "Active" });

            var auditMock = new Mock<IAuditService>();
            var service = new TimetableService(repoMock.Object, facRepoMock.Object, new QuestPdfDocumentRenderer(), auditService: auditMock.Object);

            var newId = await service.UpsertEntryAsync(new UpsertTimetableEntryRequest
            {
                AcademicYearId = 1,
                SemesterNumber = 1,
                SectionId = 1,
                CourseId = 2,
                FacultyId = 4,
                RoomId = 22,
                PeriodSlotId = 10,
                DayOfWeek = 1,
                SessionType = "Lab",
                LabBatchCode = "B"
            });

            Assert.Equal(202L, newId);
            repoMock.Verify(r => r.UpsertEntryAsync(
                It.Is<UpsertTimetableEntryRequest>(x => x.LabBatchCode == "B"),
                It.IsAny<long?>(),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task UpsertEntryAsync_BlocksSameLabBatchOrOpenElectiveCohortClashAcrossSections()
        {
            var repoMock = new Mock<ITimetableRepository>();
            repoMock.Setup(r => r.ListPeriodSlotsAsync(1, null, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { BuildTeachingSlot(10, "P3", new TimeSpan(11, 35, 0), new TimeSpan(12, 30, 0)) });
            repoMock.Setup(r => r.ListRoomsAsync(null, null, null, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new RoomDto { RoomId = 31, RoomCode = "AB1-202", IsActive = true } });
            repoMock.Setup(r => r.GetSectionLookupAsync(2, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new SectionLookupDto { SectionId = 2, AcademicYearId = 1, DepartmentId = 1, ProgramCode = "BTECH-CSE", SectionCode = "B", IsActive = true });
            repoMock.Setup(r => r.ListEntriesAsync(1, null, null, null, null, null, 3, null, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new TimetableEntryDto
                    {
                        TimetableEntryId = 301,
                        AcademicYearId = 1,
                        SemesterNumber = 1,
                        DayOfWeek = 3,
                        PeriodSlotId = 10,
                        SlotCode = "P3",
                        StartTime = new TimeSpan(11, 35, 0),
                        EndTime = new TimeSpan(12, 30, 0),
                        SectionId = 1,
                        ProgramCode = "BTECH-CSE",
                        SectionCode = "A",
                        CourseId = 1,
                        CourseCode = "CS101",
                        FacultyId = 1,
                        RoomId = 30,
                        LabBatchCode = "ALL",
                        ElectiveGroupCode = "OE-SEM1-COMP",
                        IsActive = true
                    }
                });

            var facRepoMock = new Mock<IFacultyRepository>();
            facRepoMock.Setup(f => f.GetProfileByIdAsync(2, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FacultyProfileDto { FacultyId = 2, DepartmentId = 1, FullName = "Prof. Debolina Sen", EmploymentStatus = "Active" });

            var service = new TimetableService(repoMock.Object, facRepoMock.Object, new QuestPdfDocumentRenderer());

            var ex = await Assert.ThrowsAsync<TimetableClashException>(() => service.UpsertEntryAsync(new UpsertTimetableEntryRequest
            {
                AcademicYearId = 1,
                SemesterNumber = 1,
                SectionId = 2,
                CourseId = 3,
                FacultyId = 2,
                RoomId = 31,
                PeriodSlotId = 10,
                DayOfWeek = 3,
                SessionType = "Elective",
                LabBatchCode = "ALL",
                ElectiveGroupCode = "OE-SEM1-COMP"
            }));

            Assert.Single(ex.Clashes);
            Assert.Equal(TimetableEntityConstants.ClashElectiveCohort, ex.Clashes[0].ClashType);
        }

        [Fact]
        public async Task CheckClashesAsync_RejectsBreakSlotAndNonWorkingDay()
        {
            var repoMock = new Mock<ITimetableRepository>();
            repoMock.Setup(r => r.ListPeriodSlotsAsync(1, null, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new PeriodSlotDto
                    {
                        PeriodSlotId = 3,
                        SlotCode = "BRK1",
                        SlotName = "Morning Break",
                        StartTime = new TimeSpan(11, 20, 0),
                        EndTime = new TimeSpan(11, 35, 0),
                        IsBreak = true,
                        WorkingDaysCsv = "1,2,3,4,5",
                        IsActive = true
                    },
                    new PeriodSlotDto
                    {
                        PeriodSlotId = 4,
                        SlotCode = "P3",
                        SlotName = "Period 3",
                        StartTime = new TimeSpan(11, 35, 0),
                        EndTime = new TimeSpan(12, 30, 0),
                        IsBreak = false,
                        WorkingDaysCsv = "1,2,3,4,5",
                        IsActive = true
                    }
                });

            var service = new TimetableService(repoMock.Object, new Mock<IFacultyRepository>().Object, new QuestPdfDocumentRenderer());

            await Assert.ThrowsAsync<ArgumentException>(() => service.CheckClashesAsync(new UpsertTimetableEntryRequest
            {
                AcademicYearId = 1,
                SemesterNumber = 1,
                SectionId = 1,
                CourseId = 1,
                FacultyId = 1,
                RoomId = 1,
                PeriodSlotId = 3,
                DayOfWeek = 1
            }));

            await Assert.ThrowsAsync<ArgumentException>(() => service.CheckClashesAsync(new UpsertTimetableEntryRequest
            {
                AcademicYearId = 1,
                SemesterNumber = 1,
                SectionId = 1,
                CourseId = 1,
                FacultyId = 1,
                RoomId = 1,
                PeriodSlotId = 4,
                DayOfWeek = 7
            }));
        }

        [Fact]
        public async Task AssignSubstituteAsync_RequiresApprovedLeaveAndSlotAvailabilityAndNotifies()
        {
            var monDate = new DateTime(2026, 10, 12);
            var entry = new TimetableEntryDto
            {
                TimetableEntryId = 50,
                AcademicYearId = 1,
                SemesterNumber = 1,
                DepartmentId = 1,
                ProgramCode = "BTECH-CSE",
                SectionCode = "B",
                CourseCode = "CS101",
                CourseTitle = "Programming for Problem Solving",
                RoomCode = "AB1-202",
                PeriodSlotId = 2,
                SlotCode = "P2",
                StartTime = new TimeSpan(10, 25, 0),
                EndTime = new TimeSpan(11, 20, 0),
                DayOfWeek = 1,
                FacultyId = 2,
                FacultyName = "Prof. Debolina Sen",
                IsActive = true
            };

            var repoMock = new Mock<ITimetableRepository>();
            repoMock.Setup(r => r.GetEntryByIdAsync(50, It.IsAny<CancellationToken>())).ReturnsAsync(entry);
            repoMock.Setup(r => r.ListEntriesAsync(1, null, null, 1, null, null, 1, null, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<TimetableEntryDto>());
            repoMock.Setup(r => r.ListSubstitutesAsync(null, null, null, 1, monDate, monDate, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<TimetableSubstituteDto>());
            repoMock.Setup(r => r.AssignSubstituteAsync(It.IsAny<AssignSubstituteRequest>(), 901, 500, It.IsAny<CancellationToken>()))
                .ReturnsAsync(701);

            var facRepoMock = new Mock<IFacultyRepository>();
            facRepoMock.Setup(f => f.ListLeaveRequestsAsync(2, null, null, null, monDate, monDate, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new FacultyLeaveRequestDto
                    {
                        LeaveRequestId = 901,
                        FacultyId = 2,
                        FromDate = monDate,
                        ToDate = new DateTime(2026, 10, 13),
                        Status = "Pending"
                    }
                });
            facRepoMock.Setup(f => f.GetProfileByIdAsync(1, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FacultyProfileDto
                {
                    FacultyId = 1,
                    DepartmentId = 1,
                    FullName = "Dr. Arindam Chatterjee",
                    Email = "arindam.chatterjee@vitmkolkata.edu.in",
                    EmploymentStatus = "Active"
                });
            facRepoMock.Setup(f => f.ListLeaveRequestsAsync(1, null, null, null, monDate, monDate, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<FacultyLeaveRequestDto>());

            var userMock = BuildUserMock(userId: 500, role: SecurityConstants.HOD, departmentId: 1);
            var auditMock = new Mock<IAuditService>();
            var notifyMock = new Mock<INotificationDispatcher>();
            notifyMock.Setup(n => n.EnqueueAsync(It.IsAny<NotificationDispatchRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(888);

            var service = new TimetableService(repoMock.Object, facRepoMock.Object, new QuestPdfDocumentRenderer(), userMock.Object, auditMock.Object, notifyMock.Object);

            // Fails while leave is only Pending
            await Assert.ThrowsAsync<InvalidOperationException>(() => service.AssignSubstituteAsync(new AssignSubstituteRequest
            {
                TimetableEntryId = 50,
                SubstitutionDate = monDate,
                SubstituteFacultyId = 1,
                Remarks = "Attempting substitute on pending leave"
            }));

            // Approve the leave and verify substitute succeeds + dispatches notification
            facRepoMock.Setup(f => f.ListLeaveRequestsAsync(2, null, null, null, monDate, monDate, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new FacultyLeaveRequestDto
                    {
                        LeaveRequestId = 901,
                        FacultyId = 2,
                        FromDate = monDate,
                        ToDate = new DateTime(2026, 10, 13),
                        Status = "Approved"
                    }
                });

            var assignmentId = await service.AssignSubstituteAsync(new AssignSubstituteRequest
            {
                TimetableEntryId = 50,
                SubstitutionDate = monDate,
                SubstituteFacultyId = 1,
                Remarks = "Covering CS101 Sec B"
            });

            Assert.Equal(701L, assignmentId);
            notifyMock.Verify(n => n.EnqueueAsync(
                It.Is<NotificationDispatchRequest>(r =>
                    r.JobType == "TIMETABLE_SUBSTITUTE_ASSIGNED"
                    && r.Recipient == "arindam.chatterjee@vitmkolkata.edu.in"),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task AssignSubstituteAsync_BlocksWhenSubstituteHasRegularSlotClashOrExistingArrangement()
        {
            var monDate = new DateTime(2026, 10, 12);
            var entry = new TimetableEntryDto
            {
                TimetableEntryId = 50,
                AcademicYearId = 1,
                SemesterNumber = 1,
                DepartmentId = 1,
                PeriodSlotId = 2,
                SlotCode = "P2",
                StartTime = new TimeSpan(10, 25, 0),
                EndTime = new TimeSpan(11, 20, 0),
                DayOfWeek = 1,
                FacultyId = 2,
                FacultyName = "Prof. Debolina Sen",
                IsActive = true
            };

            var repoMock = new Mock<ITimetableRepository>();
            repoMock.Setup(r => r.GetEntryByIdAsync(50, It.IsAny<CancellationToken>())).ReturnsAsync(entry);
            repoMock.Setup(r => r.ListEntriesAsync(1, null, null, 3, null, null, 1, null, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new TimetableEntryDto
                    {
                        TimetableEntryId = 60,
                        AcademicYearId = 1,
                        SemesterNumber = 1,
                        DayOfWeek = 1,
                        PeriodSlotId = 2,
                        SlotCode = "P2",
                        StartTime = new TimeSpan(10, 25, 0),
                        EndTime = new TimeSpan(11, 20, 0),
                        CourseCode = "CS191",
                        ProgramCode = "BTECH-CSE",
                        SectionCode = "A",
                        FacultyId = 3,
                        IsActive = true
                    }
                });

            var facRepoMock = new Mock<IFacultyRepository>();
            facRepoMock.Setup(f => f.ListLeaveRequestsAsync(2, null, null, null, monDate, monDate, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new FacultyLeaveRequestDto { LeaveRequestId = 901, FacultyId = 2, FromDate = monDate, ToDate = monDate, Status = "Approved" }
                });
            facRepoMock.Setup(f => f.GetProfileByIdAsync(3, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FacultyProfileDto { FacultyId = 3, DepartmentId = 1, FullName = "Mr. Subhankar Roy", EmploymentStatus = "Active" });
            facRepoMock.Setup(f => f.ListLeaveRequestsAsync(3, null, null, null, monDate, monDate, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<FacultyLeaveRequestDto>());

            var service = new TimetableService(repoMock.Object, facRepoMock.Object, new QuestPdfDocumentRenderer());

            await Assert.ThrowsAsync<TimetableClashException>(() => service.AssignSubstituteAsync(new AssignSubstituteRequest
            {
                TimetableEntryId = 50,
                SubstitutionDate = monDate,
                SubstituteFacultyId = 3
            }));
        }

        [Fact]
        public async Task ExportTimetablePdfAsync_ProducesValidPdfSignatureBytes()
        {
            var repoMock = new Mock<ITimetableRepository>();
            repoMock.Setup(r => r.GetSectionLookupAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new SectionLookupDto
                {
                    SectionId = 1,
                    DepartmentId = 1,
                    ProgramCode = "BTECH-CSE",
                    SemesterNumber = 1,
                    SectionCode = "A",
                    YearCode = "2026-27",
                    IsActive = true
                });
            repoMock.Setup(r => r.ListPeriodSlotsAsync(1, true, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    BuildTeachingSlot(1, "P1", new TimeSpan(9, 30, 0), new TimeSpan(10, 25, 0)),
                    new PeriodSlotDto { PeriodSlotId = 2, SlotCode = "BRK1", SlotName = "Break", PeriodNumber = 2, StartTime = new TimeSpan(10, 25, 0), EndTime = new TimeSpan(10, 40, 0), IsBreak = true, IsActive = true }
                });
            repoMock.Setup(r => r.ListEntriesAsync(1, 1, 1L, null, null, null, null, null, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new TimetableEntryDto
                    {
                        TimetableEntryId = 1,
                        AcademicYearId = 1,
                        YearCode = "2026-27",
                        SemesterNumber = 1,
                        SectionId = 1,
                        ProgramCode = "BTECH-CSE",
                        SectionCode = "A",
                        CourseCode = "CS101",
                        FacultyName = "Dr. Arindam Chatterjee",
                        RoomCode = "AB1-201",
                        PeriodSlotId = 1,
                        SlotCode = "P1",
                        DayOfWeek = 1,
                        LabBatchCode = "ALL",
                        IsActive = true
                    }
                });

            var service = new TimetableService(repoMock.Object, new Mock<IFacultyRepository>().Object, new QuestPdfDocumentRenderer());
            var bytes = await service.ExportTimetablePdfAsync("section", 1, academicYearId: 1, semesterNumber: 1);

            Assert.NotNull(bytes);
            Assert.True(bytes.Length > 200);
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(bytes, 0, 5));
        }

        [Fact]
        public async Task UpsertPeriodSlotAsync_UpsertBySlotCodeWithoutId_DoesNotSelfOverlap()
        {
            var repoMock = new Mock<ITimetableRepository>();
            repoMock.Setup(r => r.ListPeriodSlotsAsync(null, null, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    BuildTeachingSlot(1, "P1", new TimeSpan(9, 30, 0), new TimeSpan(10, 25, 0)),
                    BuildTeachingSlot(2, "P2", new TimeSpan(10, 25, 0), new TimeSpan(11, 20, 0))
                });
            repoMock.Setup(r => r.UpsertPeriodSlotAsync(It.IsAny<UpsertPeriodSlotRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            var service = new TimetableService(repoMock.Object, new Mock<IFacultyRepository>().Object, new QuestPdfDocumentRenderer());

            // Updating P1 by SlotCode without PeriodSlotId must succeed without false self-overlap.
            var id = await service.UpsertPeriodSlotAsync(new UpsertPeriodSlotRequest
            {
                SlotCode = "p1",
                SlotName = "Period 1 (Updated)",
                ShiftName = "Day",
                PeriodNumber = 1,
                StartTime = new TimeSpan(9, 35, 0),
                EndTime = new TimeSpan(10, 25, 0),
                WorkingDaysCsv = "1,2,3,4,5,6",
                IsActive = true
            });
            Assert.Equal(1L, id);

            // Extending P1 into P2's window must still fail as overlap against P2.
            await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpsertPeriodSlotAsync(new UpsertPeriodSlotRequest
            {
                SlotCode = "P1",
                SlotName = "Period 1 (Overlap P2)",
                ShiftName = "Day",
                PeriodNumber = 1,
                StartTime = new TimeSpan(9, 30, 0),
                EndTime = new TimeSpan(10, 45, 0),
                WorkingDaysCsv = "1,2,3,4,5,6",
                IsActive = true
            }));
        }

        [Fact]
        public async Task CheckClashesAsync_DetectsFacultyAndRoomClashesAcrossConcurrentOddSemesters()
        {
            var repoMock = new Mock<ITimetableRepository>();
            repoMock.Setup(r => r.ListPeriodSlotsAsync(1, null, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { BuildTeachingSlot(10, "P1", new TimeSpan(9, 30, 0), new TimeSpan(10, 25, 0)) });

            repoMock.Setup(r => r.ListEntriesAsync(1, null, null, null, null, null, 1, null, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new TimetableEntryDto
                    {
                        TimetableEntryId = 100,
                        AcademicYearId = 1,
                        SemesterNumber = 1,
                        DayOfWeek = 1,
                        PeriodSlotId = 10,
                        SlotCode = "P1",
                        StartTime = new TimeSpan(9, 30, 0),
                        EndTime = new TimeSpan(10, 25, 0),
                        SectionId = 1,
                        CourseId = 1,
                        FacultyId = 5,
                        RoomId = 20,
                        LabBatchCode = "ALL",
                        IsActive = true
                    }
                });

            var service = new TimetableService(repoMock.Object, new Mock<IFacultyRepository>().Object, new QuestPdfDocumentRenderer());
            var result = await service.CheckClashesAsync(new UpsertTimetableEntryRequest
            {
                AcademicYearId = 1,
                SemesterNumber = 3,
                SectionId = 2,
                CourseId = 4,
                FacultyId = 5,
                RoomId = 20,
                PeriodSlotId = 10,
                DayOfWeek = 1
            });

            Assert.True(result.HasClashes);
            Assert.Contains(result.Clashes, c => c.ClashType == TimetableEntityConstants.ClashFaculty);
            Assert.Contains(result.Clashes, c => c.ClashType == TimetableEntityConstants.ClashRoom);
            Assert.DoesNotContain(result.Clashes, c => c.ClashType == TimetableEntityConstants.ClashSectionBatch);
        }

        [Fact]
        public async Task SetEntryStatusAsync_DeactivatesAndValidatesClashesOnReactivation()
        {
            var repoMock = new Mock<ITimetableRepository>();
            repoMock.Setup(r => r.GetEntryByIdAsync(101, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new TimetableEntryDto
                {
                    TimetableEntryId = 101,
                    AcademicYearId = 1,
                    SemesterNumber = 1,
                    DayOfWeek = 2,
                    PeriodSlotId = 10,
                    SlotCode = "P1",
                    StartTime = new TimeSpan(9, 15, 0),
                    EndTime = new TimeSpan(10, 10, 0),
                    SectionId = 1,
                    ProgramCode = "BTECH-CSE",
                    SectionCode = "A",
                    CourseId = 1,
                    CourseCode = "CS101",
                    FacultyId = 5,
                    RoomId = 20,
                    LabBatchCode = "ALL",
                    IsActive = false
                });
            repoMock.Setup(r => r.ListPeriodSlotsAsync(1, null, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { BuildTeachingSlot(10, "P1", new TimeSpan(9, 15, 0), new TimeSpan(10, 10, 0)) });
            repoMock.Setup(r => r.ListEntriesAsync(1, null, null, null, null, null, 2, null, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<TimetableEntryDto>());
            repoMock.Setup(r => r.SetEntryStatusAsync(101, false, It.IsAny<CancellationToken>())).ReturnsAsync(1);
            repoMock.Setup(r => r.SetEntryStatusAsync(101, true, It.IsAny<CancellationToken>())).ReturnsAsync(1);

            var facRepoMock = new Mock<IFacultyRepository>();
            facRepoMock.Setup(f => f.GetProfileByIdAsync(5, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FacultyProfileDto { FacultyId = 5, DepartmentId = 1, FullName = "Faculty Five" });

            var adminCtx = BuildUserMock(1, SecurityConstants.SUPER_ADMIN);
            var service = new TimetableService(repoMock.Object, facRepoMock.Object, new QuestPdfDocumentRenderer(), currentUser: adminCtx.Object);

            Assert.Equal(1, await service.SetEntryStatusAsync(101, false));
            Assert.Equal(1, await service.SetEntryStatusAsync(101, true));
        }

        private static PeriodSlotDto BuildTeachingSlot(long id, string code, TimeSpan start, TimeSpan end)
        {
            return new PeriodSlotDto
            {
                PeriodSlotId = id,
                SlotCode = code,
                SlotName = $"Slot {code}",
                ShiftName = "Day",
                PeriodNumber = (int)id,
                StartTime = start,
                EndTime = end,
                IsBreak = false,
                WorkingDaysCsv = "1,2,3,4,5,6",
                IsActive = true
            };
        }

        private static Mock<ICurrentUserContext> BuildUserMock(long userId, string role, long? departmentId = null, long? facultyId = null)
        {
            var mock = new Mock<ICurrentUserContext>();
            mock.SetupGet(u => u.IsAuthenticated).Returns(true);
            mock.SetupGet(u => u.UserId).Returns(userId);
            mock.SetupGet(u => u.Username).Returns($"test.{role.ToLowerInvariant()}");
            mock.SetupGet(u => u.RoleCodes).Returns(new[] { role });
            mock.SetupGet(u => u.DepartmentId).Returns(departmentId);
            mock.SetupGet(u => u.FacultyId).Returns(facultyId);
            mock.Setup(u => u.IsInRole(It.IsAny<string>())).Returns<string>(r => string.Equals(r, role, StringComparison.OrdinalIgnoreCase));
            mock.Setup(u => u.HasAnyRole(It.IsAny<string[]>())).Returns<string[]>(roles => roles.Contains(role, StringComparer.OrdinalIgnoreCase));
            return mock;
        }
    }
}
