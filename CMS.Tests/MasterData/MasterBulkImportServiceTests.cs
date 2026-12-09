// Author: Anushka
// Date: 2026-12-02
// Purpose: Unit tests for MasterBulkImportService ClosedXML template generation, validation report, and export.

using ClosedXML.Excel;
using CMS.Business.MasterData;
using CMS.Business.Reporting;
using CMS.DataAccess.MasterData;
using CMS.Models.MasterData;
using Moq;
using Xunit;

namespace CMS.Tests.MasterData
{
    public sealed class MasterBulkImportServiceTests
    {
        [Theory]
        [InlineData("departments")]
        [InlineData("programs")]
        [InlineData("courses")]
        [InlineData("fee-heads")]
        [InlineData("holidays")]
        public void GenerateTemplate_ProducesValidXlsxWorkbook(string entityType)
        {
            var repoMock = new Mock<IMasterDataRepository>(MockBehavior.Strict);
            var service = new MasterDataService(repoMock.Object);
            var exporter = new ClosedXmlExcelExporter();
            var importService = new MasterBulkImportService(repoMock.Object, service, exporter);

            var bytes = importService.GenerateTemplate(entityType);

            Assert.True(bytes.Length > 100);
            Assert.Equal((byte)'P', bytes[0]);
            Assert.Equal((byte)'K', bytes[1]);
        }

        [Fact]
        public async Task ImportAsync_ImportsValidRowsAndReportsInvalidRows()
        {
            var repoMock = new Mock<IMasterDataRepository>();
            repoMock.Setup(r => r.UpsertDepartmentAsync(It.IsAny<UpsertDepartmentRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(11);

            var service = new MasterDataService(repoMock.Object);
            var exporter = new ClosedXmlExcelExporter();
            var importService = new MasterBulkImportService(repoMock.Object, service, exporter);

            using var workbook = new XLWorkbook();
            var ws = workbook.Worksheets.Add("Departments");
            ws.Cell(1, 1).Value = "DepartmentCode";
            ws.Cell(1, 2).Value = "DepartmentName";
            ws.Cell(1, 3).Value = "ShortName";
            ws.Cell(1, 4).Value = "IsAcademic";
            ws.Cell(1, 5).Value = "IsActive";

            ws.Cell(2, 1).Value = "IT";
            ws.Cell(2, 2).Value = "Information Technology";
            ws.Cell(2, 3).Value = "IT";
            ws.Cell(2, 4).Value = "true";
            ws.Cell(2, 5).Value = "true";

            // Invalid row missing DepartmentName
            ws.Cell(3, 1).Value = "BAD";
            ws.Cell(3, 2).Value = "";
            ws.Cell(3, 3).Value = "BAD";

            using var ms = new MemoryStream();
            workbook.SaveAs(ms);
            ms.Position = 0;

            var result = await importService.ImportAsync("departments", ms);

            Assert.Equal("departments", result.EntityType);
            Assert.Equal(2, result.TotalRows);
            Assert.Equal(1, result.ImportedCount);
            Assert.Equal(1, result.ErrorCount);
            Assert.Single(result.Errors);
            Assert.Equal(3, result.Errors[0].RowNumber);
            Assert.Equal("BAD", result.Errors[0].Identifier);
        }

        [Fact]
        public async Task ImportAsync_RejectsNonOpenXmlPayload()
        {
            var repoMock = new Mock<IMasterDataRepository>(MockBehavior.Strict);
            var service = new MasterDataService(repoMock.Object);
            var importService = new MasterBulkImportService(repoMock.Object, service, new ClosedXmlExcelExporter());

            using var invalidStream = new MemoryStream("not-an-excel-file"u8.ToArray());

            await Assert.ThrowsAsync<ArgumentException>(() => importService.ImportAsync("departments", invalidStream));
        }

        [Fact]
        public async Task ImportAndExport_SupportProgramsCoursesFeeHeadsAndHolidays()
        {
            var repoMock = new Mock<IMasterDataRepository>();
            repoMock.Setup(r => r.ListDepartmentsAsync(null, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new DepartmentDto { DepartmentId = 1, DepartmentCode = "CSE", DepartmentName = "CSE", IsActive = true } });
            repoMock.Setup(r => r.ListProgramsAsync(null, null, null, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new ProgramDto { ProgramId = 10, DepartmentId = 1, DepartmentCode = "CSE", ProgramCode = "BTECH-CSE", ProgramName = "B.Tech CSE", DegreeLevel = "UG", DurationYears = 4, TotalSemesters = 8, IntakeCapacity = 60, IsActive = true } });
            repoMock.Setup(r => r.ListAcademicYearsAsync(null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new AcademicYearDto { AcademicYearId = 1, YearCode = "2026-27", YearName = "AY 2026-27" } });
            repoMock.Setup(r => r.ListCoursesAsync(null, null, null, null, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new CourseDto { CourseId = 1, DepartmentCode = "CSE", ProgramCode = "BTECH-CSE", CourseCode = "CS101", CourseTitle = "Programming", CourseType = "Theory", SemesterNumber = 1, Credits = 4 } });
            repoMock.Setup(r => r.ListFeeHeadsAsync(null, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new FeeHeadDto { FeeHeadId = 1, FeeHeadCode = "TUITION", FeeHeadName = "Tuition Fee", Category = "Tuition" } });
            repoMock.Setup(r => r.ListHolidaysAsync(null, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new HolidayDto { HolidayId = 1, YearCode = "2026-27", HolidayDate = new DateTime(2026, 8, 15), HolidayName = "Independence Day", HolidayType = "National" } });

            repoMock.Setup(r => r.UpsertProgramAsync(It.IsAny<UpsertProgramRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(10L);
            repoMock.Setup(r => r.UpsertCourseAsync(It.IsAny<UpsertCourseRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(20L);
            repoMock.Setup(r => r.UpsertFeeHeadAsync(It.IsAny<UpsertFeeHeadRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(30L);
            repoMock.Setup(r => r.UpsertHolidayAsync(It.IsAny<UpsertHolidayRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(40L);

            var service = new MasterDataService(repoMock.Object);
            var importService = new MasterBulkImportService(repoMock.Object, service, new ClosedXmlExcelExporter());

            async Task<MasterBulkImportResultDto> RunImport(string entityType, string[,] rows)
            {
                using var wb = new XLWorkbook();
                var ws = wb.Worksheets.Add("Sheet1");
                for (int r = 0; r < rows.GetLength(0); r++)
                    for (int c = 0; c < rows.GetLength(1); c++)
                        ws.Cell(r + 1, c + 1).Value = rows[r, c];
                using var ms = new MemoryStream();
                wb.SaveAs(ms);
                ms.Position = 0;
                return await importService.ImportAsync(entityType, ms);
            }

            var progRes = await RunImport("programs", new[,]
            {
                { "DepartmentCode", "ProgramCode", "ProgramName", "DegreeLevel", "DurationYears", "TotalSemesters", "IntakeCapacity", "IsActive" },
                { "CSE", "MTECH-AI", "M.Tech AI", "PG", "2", "4", "30", "true" }
            });
            Assert.Equal(1, progRes.ImportedCount);

            var courseRes = await RunImport("courses", new[,]
            {
                { "DepartmentCode", "ProgramCode", "CourseCode", "CourseTitle", "CourseType", "SemesterNumber", "Credits", "MaxInternalMarks", "MaxExternalMarks", "IsActive" },
                { "CSE", "BTECH-CSE", "CS201", "Data Structures", "Theory", "3", "4", "40", "60", "true" }
            });
            Assert.Equal(1, courseRes.ImportedCount);

            var fhRes = await RunImport("fee-heads", new[,]
            {
                { "FeeHeadCode", "FeeHeadName", "Category", "IsRefundable", "IsActive" },
                { "EXAM", "Exam Fee", "Exam", "false", "true" }
            });
            Assert.Equal(1, fhRes.ImportedCount);

            var holRes = await RunImport("holidays", new[,]
            {
                { "YearCode", "HolidayDate", "HolidayName", "HolidayType", "IsActive" },
                { "2026-27", "2026-10-02", "Gandhi Jayanti", "National", "true" }
            });
            Assert.Equal(1, holRes.ImportedCount);

            foreach (var ent in new[] { "departments", "programs", "courses", "fee-heads", "holidays" })
            {
                var exported = await importService.ExportAsync(ent);
                Assert.Equal((byte)'P', exported[0]);
            }
        }
    }
}
