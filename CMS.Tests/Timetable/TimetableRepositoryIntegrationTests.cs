// Author: Anushka
// Date: 2026-12-02
// Purpose: LocalDB integration tests verifying seeded Indian Timetable data, atomic SQL 4-way clash detection, and substitute SPs against CMS_Dev.

using CMS.DataAccess.Core;
using CMS.DataAccess.Faculty;
using CMS.DataAccess.MasterData;
using CMS.DataAccess.Timetable;
using CMS.Models.Timetable;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using Xunit;

namespace CMS.Tests.Timetable
{
    public sealed class TimetableRepositoryIntegrationTests
    {
        private const string LocalDbConnectionString =
            "Server=(localdb)\\MSSQLLocalDB;Database=CMS_Dev;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=True;";

        [Fact]
        public async Task SeededTimetableData_LoadsAcrossAllTtStoredProcedures()
        {
            var sqlHelper = new SqlHelper(
                Options.Create(new DatabaseOptions { DefaultConnection = LocalDbConnectionString }));

            var ttRepo = new SqlTimetableRepository(sqlHelper);
            var mstRepo = new SqlMasterDataRepository(sqlHelper);

            var activeYear = (await mstRepo.ListAcademicYearsAsync()).First(y => y.YearCode == "2026-27");
            var slots = await ttRepo.ListPeriodSlotsAsync(activeYear.AcademicYearId, activeOnly: true, includeBreaks: true);
            Assert.Contains(slots, s => s.SlotCode == "P1" && !s.IsBreak);
            Assert.Contains(slots, s => s.SlotCode == "BRK1" && s.IsBreak);
            Assert.Contains(slots, s => s.SlotCode == "LUNCH" && s.IsBreak);

            var rooms = await ttRepo.ListRoomsAsync(activeOnly: true);
            Assert.Contains(rooms, r => r.RoomCode == "AB1-201" && r.RoomType == "Classroom");
            Assert.Contains(rooms, r => r.RoomCode == "CSE-LAB-1" && r.RoomType == "Lab" && r.HasComputers);
            Assert.Contains(rooms, r => r.RoomCode == "SEM-HALL-1" && r.RoomType == "SeminarHall");

            var entries = await ttRepo.ListEntriesAsync(academicYearId: activeYear.AcademicYearId, semesterNumber: 1, activeOnly: true);
            Assert.True(entries.Count >= 14);
            Assert.Contains(entries, e => e.SectionCode == "A" && e.LabBatchCode == "A" && e.SlotCode == "P2" && e.DayOfWeek == 1);
            Assert.Contains(entries, e => e.SectionCode == "A" && e.LabBatchCode == "B" && e.SlotCode == "P2" && e.DayOfWeek == 1);
            Assert.Contains(entries, e => e.ElectiveGroupCode == "OE-SEM1-COMP");

            var substitutes = await ttRepo.ListSubstitutesAsync(academicYearId: activeYear.AcademicYearId);
            Assert.Contains(substitutes, s =>
                s.SubstitutionDate.Date == new DateTime(2026, 10, 12)
                && s.CourseCode == "CS101"
                && s.SectionCode == "B"
                && s.LeaveRequestId.HasValue);
        }

        [Fact]
        public async Task AtomicSqlFourWayClashAndSubstituteLifecycle_WorkEndToEnd()
        {
            var sqlHelper = new SqlHelper(
                Options.Create(new DatabaseOptions { DefaultConnection = LocalDbConnectionString }));

            var ttRepo = new SqlTimetableRepository(sqlHelper);
            var mstRepo = new SqlMasterDataRepository(sqlHelper);
            var facRepo = new SqlFacultyRepository(sqlHelper);

            var activeYear = (await mstRepo.ListAcademicYearsAsync()).First(y => y.YearCode == "2026-27");
            var cse = (await mstRepo.ListDepartmentsAsync(activeOnly: true)).First(d => d.DepartmentCode == "CSE");
            var cseProg = (await mstRepo.ListProgramsAsync(departmentId: cse.DepartmentId, activeOnly: true)).First(p => p.ProgramCode == "BTECH-CSE");
            var secA = (await mstRepo.ListSectionsAsync(programId: cseProg.ProgramId, academicYearId: activeYear.AcademicYearId, semesterNumber: 1, activeOnly: true))
                .First(s => s.SectionCode == "A");
            var secB = (await mstRepo.ListSectionsAsync(programId: cseProg.ProgramId, academicYearId: activeYear.AcademicYearId, semesterNumber: 1, activeOnly: true))
                .First(s => s.SectionCode == "B");
            var cs191 = (await mstRepo.ListCoursesAsync(departmentId: cse.DepartmentId, activeOnly: true)).First(c => c.CourseCode == "CS191");
            var cs101 = (await mstRepo.ListCoursesAsync(departmentId: cse.DepartmentId, activeOnly: true)).First(c => c.CourseCode == "CS101");

            var fac1 = (await facRepo.ListProfilesAsync(departmentId: cse.DepartmentId)).First(f => f.EmployeeCode == "FAC-CSE-001");
            var fac2 = (await facRepo.ListProfilesAsync(departmentId: cse.DepartmentId)).First(f => f.EmployeeCode == "FAC-CSE-002");
            var fac5 = (await facRepo.ListProfilesAsync()).First(f => f.EmployeeCode == "FAC-BBA-001");

            var slots = await ttRepo.ListPeriodSlotsAsync(activeYear.AcademicYearId, activeOnly: true, includeBreaks: false);
            var p2 = slots.First(s => s.SlotCode == "P2");
            var p3 = slots.First(s => s.SlotCode == "P3");
            var p6 = slots.First(s => s.SlotCode == "P6");

            var rooms = await ttRepo.ListRoomsAsync(activeOnly: true);
            var lab1 = rooms.First(r => r.RoomCode == "CSE-LAB-1");
            var semHall = rooms.First(r => r.RoomCode == "SEM-HALL-1");

            var tempRoomCode = "IT-RM-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
            long? createdRoomId = null;
            var createdEntryIds = new List<long>();
            long? createdSubId = null;

            try
            {
                createdRoomId = await ttRepo.UpsertRoomAsync(new UpsertRoomRequest
                {
                    DepartmentId = cse.DepartmentId,
                    RoomCode = tempRoomCode,
                    RoomName = "Integration Test Lab",
                    BuildingName = "Test Block",
                    RoomType = "Lab",
                    Capacity = 30,
                    HasComputers = true,
                    IsActive = true
                });

                // 1. Lab Batch C alongside existing seeded Mon P2 Batch A & B in Sec A succeeds!
                var batchCId = await ttRepo.UpsertEntryAsync(new UpsertTimetableEntryRequest
                {
                    AcademicYearId = activeYear.AcademicYearId,
                    SemesterNumber = 1,
                    SectionId = secA.SectionId,
                    CourseId = cs191.CourseId,
                    FacultyId = fac5.FacultyId,
                    RoomId = createdRoomId.Value,
                    PeriodSlotId = p2.PeriodSlotId,
                    DayOfWeek = 1,
                    SessionType = "Lab",
                    LabBatchCode = "C",
                    Remarks = "Integration test Batch C split"
                }, 1);
                createdEntryIds.Add(batchCId);

                // 2. Faculty clash on Mon P2 (fac5 already scheduled in batchCId)
                await Assert.ThrowsAsync<TimetableClashException>(() => ttRepo.UpsertEntryAsync(new UpsertTimetableEntryRequest
                {
                    AcademicYearId = activeYear.AcademicYearId,
                    SemesterNumber = 1,
                    SectionId = secB.SectionId,
                    CourseId = cs101.CourseId,
                    FacultyId = fac5.FacultyId,
                    RoomId = semHall.RoomId,
                    PeriodSlotId = p2.PeriodSlotId,
                    DayOfWeek = 1,
                    SessionType = "Theory",
                    LabBatchCode = "ALL"
                }, 1));

                // 3. Room clash on Mon P2 (lab1 is occupied by Batch A)
                await Assert.ThrowsAsync<TimetableClashException>(() => ttRepo.UpsertEntryAsync(new UpsertTimetableEntryRequest
                {
                    AcademicYearId = activeYear.AcademicYearId,
                    SemesterNumber = 1,
                    SectionId = secB.SectionId,
                    CourseId = cs101.CourseId,
                    FacultyId = fac1.FacultyId,
                    RoomId = lab1.RoomId,
                    PeriodSlotId = p2.PeriodSlotId,
                    DayOfWeek = 1,
                    SessionType = "Theory",
                    LabBatchCode = "ALL"
                }, 1));

                // 4. Open-Elective cohort clash on Wed P3 (OE-SEM1-COMP already seeded for Sec A)
                await Assert.ThrowsAsync<TimetableClashException>(() => ttRepo.UpsertEntryAsync(new UpsertTimetableEntryRequest
                {
                    AcademicYearId = activeYear.AcademicYearId,
                    SemesterNumber = 1,
                    SectionId = secB.SectionId,
                    CourseId = cs101.CourseId,
                    FacultyId = fac5.FacultyId,
                    RoomId = createdRoomId.Value,
                    PeriodSlotId = p3.PeriodSlotId,
                    DayOfWeek = 3,
                    SessionType = "Elective",
                    LabBatchCode = "ALL",
                    ElectiveGroupCode = "OE-SEM1-COMP"
                }, 1));

                // 5. Schedule fac2 on Tue P6 (free slot) and assign substitute on 2026-10-13 (Approved CL day 2!)
                var tueP6Id = await ttRepo.UpsertEntryAsync(new UpsertTimetableEntryRequest
                {
                    AcademicYearId = activeYear.AcademicYearId,
                    SemesterNumber = 1,
                    SectionId = secB.SectionId,
                    CourseId = cs101.CourseId,
                    FacultyId = fac2.FacultyId,
                    RoomId = createdRoomId.Value,
                    PeriodSlotId = p6.PeriodSlotId,
                    DayOfWeek = 2,
                    SessionType = "Theory",
                    LabBatchCode = "ALL",
                    Remarks = "IT Tue P6 entry for substitute test"
                }, 1);
                createdEntryIds.Add(tueP6Id);

                var tueDate = new DateTime(2026, 10, 13);
                var availableSubs = await ttRepo.ListAvailableSubstitutesAsync(tueP6Id, tueDate);
                Assert.Contains(availableSubs, s => s.FacultyId == fac1.FacultyId);

                createdSubId = await ttRepo.AssignSubstituteAsync(new AssignSubstituteRequest
                {
                    TimetableEntryId = tueP6Id,
                    SubstitutionDate = tueDate,
                    SubstituteFacultyId = fac1.FacultyId,
                    Remarks = "IT substitute assignment"
                }, null, 1);

                var updated = await ttRepo.UpdateSubstituteStatusAsync(createdSubId.Value, "Confirmed", "Confirmed in IT");
                Assert.Equal(1, updated);

                var loadedSub = await ttRepo.GetSubstituteByIdAsync(createdSubId.Value);
                Assert.NotNull(loadedSub);
                Assert.Equal("Confirmed", loadedSub.Status);
            }
            finally
            {
                await CleanupTestRecordsAsync(createdSubId, createdEntryIds, createdRoomId);
            }
        }

        private static async Task CleanupTestRecordsAsync(long? substituteId, IReadOnlyCollection<long> entryIds, long? roomId)
        {
            await using var conn = new SqlConnection(LocalDbConnectionString);
            await conn.OpenAsync();

            if (substituteId.HasValue)
            {
                await using var subCmd = conn.CreateCommand();
                subCmd.CommandText = "DELETE FROM [tt].[TimetableSubstitutes] WHERE [SubstituteAssignmentId] = @Id;";
                subCmd.Parameters.AddWithValue("@Id", substituteId.Value);
                await subCmd.ExecuteNonQueryAsync();
            }

            foreach (var entryId in entryIds)
            {
                await using var entryCmd = conn.CreateCommand();
                entryCmd.CommandText = @"
                    DELETE FROM [tt].[TimetableSubstitutes] WHERE [TimetableEntryId] = @Id;
                    DELETE FROM [tt].[TimetableEntries] WHERE [TimetableEntryId] = @Id;";
                entryCmd.Parameters.AddWithValue("@Id", entryId);
                await entryCmd.ExecuteNonQueryAsync();
            }

            if (roomId.HasValue)
            {
                await using var roomCmd = conn.CreateCommand();
                roomCmd.CommandText = "DELETE FROM [tt].[Rooms] WHERE [RoomId] = @Id;";
                roomCmd.Parameters.AddWithValue("@Id", roomId.Value);
                await roomCmd.ExecuteNonQueryAsync();
            }
        }
    }
}
