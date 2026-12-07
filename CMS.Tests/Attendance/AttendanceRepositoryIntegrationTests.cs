// Author: Anushka
// Date: 2026-12-03
// Purpose: LocalDB integration tests verifying seeded Indian Attendance data, 168h cooldown hysteresis, 60s biometric debounce, and Exam Eligibility contract against CMS_Dev.

using CMS.DataAccess.Attendance;
using CMS.DataAccess.Core;
using CMS.DataAccess.MasterData;
using CMS.Models.Attendance;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using Xunit;

namespace CMS.Tests.Attendance
{
    public sealed class AttendanceRepositoryIntegrationTests
    {
        private const string LocalDbConnectionString =
            "Server=(localdb)\\MSSQLLocalDB;Database=CMS_Dev;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=True;";

        [Fact]
        public async Task SeededAttendanceData_CalculatesPercentagesAndExamEligibilityCorrectly()
        {
            var sqlHelper = new SqlHelper(Options.Create(new DatabaseOptions { DefaultConnection = LocalDbConnectionString }));
            var attRepo = new SqlAttendanceRepository(sqlHelper);
            var mstRepo = new SqlMasterDataRepository(sqlHelper);

            var activeYear = (await mstRepo.ListAcademicYearsAsync()).First(y => y.YearCode == "2026-27");
            var sessions = await attRepo.ListSessionsAsync(academicYearId: activeYear.AcademicYearId);
            Assert.True(sessions.Count >= 4);

            var eligibility = await attRepo.GetExamEligibilitySummaryAsync(activeYear.AcademicYearId, semesterNumber: 1);
            var rahul = eligibility.First(e => e.EnrolmentNo == "VITM26CSE001");
            var priya = eligibility.First(e => e.EnrolmentNo == "VITM26CSE002");
            var amitava = eligibility.First(e => e.EnrolmentNo == "VITM26CSE003");
            var sneha = eligibility.First(e => e.EnrolmentNo == "VITM26CSE004");

            Assert.Equal(100.00m, rahul.OverallPercent);
            Assert.Equal("Eligible", rahul.EligibilityStatus);
            Assert.Equal(75.00m, priya.OverallPercent);
            Assert.Equal("Eligible", priya.EligibilityStatus);
            Assert.Equal(75.00m, amitava.OverallPercent);
            Assert.Equal("Eligible", amitava.EligibilityStatus);
            Assert.Equal(50.00m, sneha.OverallPercent);
            Assert.Equal("Detained", sneha.EligibilityStatus);

            var condonations = await attRepo.ListCondonationsAsync(academicYearId: activeYear.AcademicYearId, studentId: sneha.StudentId);
            Assert.Contains(condonations, c => c.Status == "Pending" && c.EnrolmentNo == "VITM26CSE004");
        }

        [Fact]
        public async Task AlertCooldown168h_And_BiometricDebounce60s_EnforcedAtomicallyInSql()
        {
            var sqlHelper = new SqlHelper(Options.Create(new DatabaseOptions { DefaultConnection = LocalDbConnectionString }));
            var attRepo = new SqlAttendanceRepository(sqlHelper);
            var mstRepo = new SqlMasterDataRepository(sqlHelper);

            var activeYear = (await mstRepo.ListAcademicYearsAsync()).First(y => y.YearCode == "2026-27");
            var cs101 = (await mstRepo.ListCoursesAsync(activeOnly: true)).First(c => c.CourseCode == "CS101");

            const long syntheticStudentId = 990777L;
            var empCode = "IT-BIO-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();

            try
            {
                var firstAlert = await attRepo.TryRecordAlertWithCooldownAsync(
                    activeYear.AcademicYearId,
                    syntheticStudentId,
                    cs101.CourseId,
                    62.50m,
                    75.00m,
                    "SMS",
                    "+919800000000",
                    cooldownHours: 168,
                    outboxJobId: null);

                var secondAlert = await attRepo.TryRecordAlertWithCooldownAsync(
                    activeYear.AcademicYearId,
                    syntheticStudentId,
                    cs101.CourseId,
                    61.00m,
                    75.00m,
                    "SMS",
                    "+919800000000",
                    cooldownHours: 168,
                    outboxJobId: null);

                Assert.True(firstAlert);
                Assert.False(secondAlert);

                var baseTime = new DateTime(2026, 9, 15, 4, 0, 0, DateTimeKind.Utc);
                var p1 = await attRepo.InsertBiometricPunchWithDebounceAsync(
                    new BiometricPunchInput { EmployeeCode = empCode, DeviceId = "GATE-01", PunchTimeUtc = baseTime, Direction = "IN" },
                    "CSV",
                    60);
                var p2 = await attRepo.InsertBiometricPunchWithDebounceAsync(
                    new BiometricPunchInput { EmployeeCode = empCode, DeviceId = "GATE-01", PunchTimeUtc = baseTime.AddSeconds(30), Direction = "IN" },
                    "CSV",
                    60);
                var p3 = await attRepo.InsertBiometricPunchWithDebounceAsync(
                    new BiometricPunchInput { EmployeeCode = empCode, DeviceId = "GATE-01", PunchTimeUtc = baseTime.AddSeconds(75), Direction = "OUT" },
                    "CSV",
                    60);

                Assert.True(p1);
                Assert.False(p2);
                Assert.True(p3);

                var logs = await attRepo.ListBiometricPunchesAsync(empCode, 10);
                Assert.Equal(2, logs.Count);
            }
            finally
            {
                await using var conn = new SqlConnection(LocalDbConnectionString);
                await conn.OpenAsync();
                await using var cmd = new SqlCommand(
                    "DELETE FROM [att].[AttendanceThresholdAlerts] WHERE [StudentId] = @StudentId; DELETE FROM [att].[BiometricPunchLogs] WHERE [EmployeeCode] = @EmpCode;",
                    conn);
                cmd.Parameters.AddWithValue("@StudentId", syntheticStudentId);
                cmd.Parameters.AddWithValue("@EmpCode", empCode);
                await cmd.ExecuteNonQueryAsync();
            }
        }
    }
}
