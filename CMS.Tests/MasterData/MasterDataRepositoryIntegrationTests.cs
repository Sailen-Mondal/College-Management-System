// Author: Anushka
// Date: 2026-12-02
// Purpose: LocalDB integration tests verifying seeded Indian Master Data and usp_MST_* stored procedures against CMS_Dev.

using CMS.DataAccess.Core;
using CMS.DataAccess.MasterData;
using CMS.Models.MasterData;
using Microsoft.Extensions.Options;
using Xunit;

namespace CMS.Tests.MasterData
{
    public sealed class MasterDataRepositoryIntegrationTests
    {
        private const string LocalDbConnectionString =
            "Server=(localdb)\\MSSQLLocalDB;Database=CMS_Dev;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=True;";

        [Fact]
        public async Task SeededMasterData_LoadsAcrossAllMstStoredProcedures()
        {
            var sqlHelper = new SqlHelper(
                Options.Create(new DatabaseOptions { DefaultConnection = LocalDbConnectionString }));

            var healthRepo = new SqlSystemHealthRepository(sqlHelper);
            var health = await healthRepo.CheckHealthAsync();
            Assert.NotNull(health);
            Assert.True(health.IsHealthy, "LocalDB CMS_Dev must be reachable and synced.");

            var repo = new SqlMasterDataRepository(sqlHelper);

            var institution = await repo.GetInstitutionProfileAsync();
            Assert.NotNull(institution);
            Assert.Equal("VITM-KOL", institution.InstitutionCode);
            Assert.Equal("INR", institution.DefaultCurrency);

            var years = await repo.ListAcademicYearsAsync();
            Assert.Contains(years, y => y.YearCode == "2026-27" && y.LifecycleState == AcademicYearLifecycleStates.AcademicActive && y.IsCurrentDefault);
            Assert.Contains(years, y => y.YearCode == "2027-28" && y.LifecycleState == AcademicYearLifecycleStates.AdmissionsOpen);

            var activeYear = years.First(y => y.YearCode == "2026-27");
            var semesters = await repo.ListSemestersByYearAsync(activeYear.AcademicYearId);
            Assert.True(semesters.Count >= 2);

            var departments = await repo.ListDepartmentsAsync(activeOnly: true);
            Assert.Contains(departments, d => d.DepartmentCode == "CSE");

            var programs = await repo.ListProgramsAsync(activeOnly: true);
            Assert.Contains(programs, p => p.ProgramCode == "BTECH-CSE");

            var courses = await repo.ListCoursesAsync(activeOnly: true);
            Assert.Contains(courses, c => c.CourseCode == "CS101");

            var sections = await repo.ListSectionsAsync(academicYearId: activeYear.AcademicYearId);
            Assert.True(sections.Count >= 2);

            var regulations = await repo.ListRegulationsAsync(activeOnly: true);
            var cseReg = regulations.First(r => r.RegulationCode == "R2026-CSE");
            var grading = await repo.ListGradingSchemeByRegulationAsync(cseReg.RegulationId);
            Assert.Equal(8, grading.Count);

            var feeHeads = await repo.ListFeeHeadsAsync(activeOnly: true);
            Assert.Contains(feeHeads, f => f.FeeHeadCode == "TUITION");

            var holidays = await repo.ListHolidaysAsync(academicYearId: activeYear.AcademicYearId);
            Assert.True(holidays.Count >= 4);
        }
    }
}
