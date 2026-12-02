// Author: Anushka
// Date: 2026-12-02
// Purpose: LocalDB integration tests verifying seeded Indian Faculty data and usp_FAC_* stored procedures against CMS_Dev.

using CMS.DataAccess.Core;
using CMS.DataAccess.Faculty;
using CMS.DataAccess.MasterData;
using CMS.Models.Faculty;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using Xunit;

namespace CMS.Tests.Faculty
{
    public sealed class FacultyRepositoryIntegrationTests
    {
        private const string LocalDbConnectionString =
            "Server=(localdb)\\MSSQLLocalDB;Database=CMS_Dev;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=True;";

        [Fact]
        public async Task SeededFacultyData_LoadsAcrossAllFacStoredProcedures()
        {
            var sqlHelper = new SqlHelper(
                Options.Create(new DatabaseOptions { DefaultConnection = LocalDbConnectionString }));

            var repo = new SqlFacultyRepository(sqlHelper);
            var mstRepo = new SqlMasterDataRepository(sqlHelper);

            var profiles = await repo.ListProfilesAsync();
            Assert.Contains(profiles, p => p.EmployeeCode == "FAC-CSE-001" && p.IsHod);
            Assert.Contains(profiles, p => p.EmployeeCode == "FAC-CSE-002");
            Assert.Contains(profiles, p => p.EmployeeCode == "FAC-CSE-003");

            var hod = profiles.First(p => p.EmployeeCode == "FAC-CSE-001");
            var byId = await repo.GetProfileByIdAsync(facultyId: hod.FacultyId);
            Assert.NotNull(byId);
            Assert.Equal(hod.EmployeeCode, byId.EmployeeCode);

            var years = await mstRepo.ListAcademicYearsAsync();
            var activeYear = years.First(y => y.YearCode == "2026-27");

            var allocations = await repo.ListSubjectAllocationsAsync(academicYearId: activeYear.AcademicYearId, activeOnly: true);
            Assert.True(allocations.Count >= 5);

            var leaveTypes = await repo.ListLeaveTypesAsync(activeOnly: true);
            Assert.Contains(leaveTypes, lt => lt.LeaveCode == "CL" && lt.IsPaid);
            Assert.Contains(leaveTypes, lt => lt.LeaveCode == "LWP" && !lt.IsPaid);

            var balances = await repo.ListLeaveBalancesAsync(academicYearId: activeYear.AcademicYearId);
            Assert.Contains(balances, b => b.EmployeeCode == "FAC-CSE-002" && b.LeaveCode == "CL" && b.UsedDays >= 2m);

            var leaves = await repo.ListLeaveRequestsAsync(academicYearId: activeYear.AcademicYearId);
            Assert.Contains(leaves, l => l.EmployeeCode == "FAC-CSE-002" && l.Status == "Approved");
            Assert.Contains(leaves, l => l.EmployeeCode == "FAC-CSE-003" && l.Status == "Pending");

            var workload = await repo.GetWorkloadReportAsync(academicYearId: activeYear.AcademicYearId);
            Assert.Contains(workload, w => w.EmployeeCode == "FAC-CSE-002" && w.TotalWeeklyHours >= 8m);

            var payrollOct = await repo.GetMonthlyPayrollSummaryAsync(2026, 10);
            var debolinaPayroll = payrollOct.First(p => p.EmployeeCode == "FAC-CSE-002");
            Assert.Equal(31, debolinaPayroll.TotalCalendarDays);
            Assert.True(debolinaPayroll.HolidayDays >= 2);
            Assert.True(debolinaPayroll.PaidLeaveDays >= 2m);
            Assert.Equal(31m, debolinaPayroll.PayableDays);

            var feedbackSummary = await repo.GetFeedbackSummaryAsync(facultyId: hod.FacultyId, academicYearId: activeYear.AcademicYearId);
            Assert.Single(feedbackSummary);
            Assert.Equal(2, feedbackSummary[0].ResponseCount);

            var comments = await repo.ListFeedbackCommentsAsync(hod.FacultyId, academicYearId: activeYear.AcademicYearId);
            Assert.Equal(2, comments.Count);
        }

        [Fact]
        public async Task LeaveApplyApproveAndCancel_ReconcilesLeaveBalanceAtomically()
        {
            var sqlHelper = new SqlHelper(
                Options.Create(new DatabaseOptions { DefaultConnection = LocalDbConnectionString }));

            var repo = new SqlFacultyRepository(sqlHelper);
            var mstRepo = new SqlMasterDataRepository(sqlHelper);

            var departments = await mstRepo.ListDepartmentsAsync(activeOnly: true);
            var cse = departments.First(d => d.DepartmentCode == "CSE");
            var activeYear = (await mstRepo.ListAcademicYearsAsync()).First(y => y.YearCode == "2026-27");
            var clType = (await repo.ListLeaveTypesAsync(activeOnly: true)).First(lt => lt.LeaveCode == "CL");

            var empCode = "FAC-IT-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
            long? createdFacultyId = null;

            try
            {
                createdFacultyId = await repo.UpsertProfileAsync(new UpsertFacultyProfileRequest
                {
                    DepartmentId = cse.DepartmentId,
                    EmployeeCode = empCode,
                    FirstName = "Integration",
                    LastName = "Tester",
                    Email = $"{empCode.ToLowerInvariant()}@vitmkolkata.edu.in",
                    DateOfJoining = new DateTime(2025, 7, 1),
                    Designation = "Lecturer",
                    Qualification = "M.Tech",
                    EmploymentType = "Permanent",
                    EmploymentStatus = "Active",
                    ExperienceYears = 2m,
                    MaxWeeklyHours = 18
                });

                var provisioned = await repo.InitializeLeaveBalancesForFacultyAsync(createdFacultyId.Value, activeYear.AcademicYearId);
                Assert.True(provisioned >= 5);

                var leaveId = await repo.ApplyLeaveRequestAsync(new ApplyFacultyLeaveRequest
                {
                    FacultyId = createdFacultyId.Value,
                    AcademicYearId = activeYear.AcademicYearId,
                    LeaveTypeId = clType.LeaveTypeId,
                    FromDate = new DateTime(2027, 2, 10),
                    ToDate = new DateTime(2027, 2, 11),
                    Reason = "Integration test leave lifecycle"
                }, 2m);

                var afterApply = (await repo.ListLeaveBalancesAsync(createdFacultyId.Value, activeYear.AcademicYearId))
                    .First(b => b.LeaveTypeId == clType.LeaveTypeId);
                Assert.Equal(2m, afterApply.PendingDays);
                Assert.Equal(0m, afterApply.UsedDays);
                Assert.Equal(10m, afterApply.RemainingDays);

                var approvedCount = await repo.ReviewLeaveRequestAsync(leaveId, "Approved", 1, "HOD", "Approved in IT");
                Assert.Equal(1, approvedCount);

                var afterApprove = (await repo.ListLeaveBalancesAsync(createdFacultyId.Value, activeYear.AcademicYearId))
                    .First(b => b.LeaveTypeId == clType.LeaveTypeId);
                Assert.Equal(0m, afterApprove.PendingDays);
                Assert.Equal(2m, afterApprove.UsedDays);
                Assert.Equal(10m, afterApprove.RemainingDays);

                var cancelledCount = await repo.ReviewLeaveRequestAsync(leaveId, "Cancelled", 1, "PRINCIPAL", "Cancelled in IT");
                Assert.Equal(1, cancelledCount);

                var afterCancel = (await repo.ListLeaveBalancesAsync(createdFacultyId.Value, activeYear.AcademicYearId))
                    .First(b => b.LeaveTypeId == clType.LeaveTypeId);
                Assert.Equal(0m, afterCancel.PendingDays);
                Assert.Equal(0m, afterCancel.UsedDays);
                Assert.Equal(12m, afterCancel.RemainingDays);
            }
            finally
            {
                if (createdFacultyId.HasValue)
                {
                    await CleanupTestFacultyAsync(createdFacultyId.Value);
                }
            }
        }

        private static async Task CleanupTestFacultyAsync(long facultyId)
        {
            await using var conn = new SqlConnection(LocalDbConnectionString);
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                DELETE FROM [fac].[FacultyLeaveRequests] WHERE [FacultyId] = @FacultyId;
                DELETE FROM [fac].[LeaveBalances] WHERE [FacultyId] = @FacultyId;
                DELETE FROM [fac].[FacultyFeedback] WHERE [FacultyId] = @FacultyId;
                DELETE FROM [fac].[SubjectAllocations] WHERE [FacultyId] = @FacultyId;
                DELETE FROM [fac].[FacultyProfiles] WHERE [FacultyId] = @FacultyId;";
            cmd.Parameters.AddWithValue("@FacultyId", facultyId);
            await cmd.ExecuteNonQueryAsync();
        }
    }
}
