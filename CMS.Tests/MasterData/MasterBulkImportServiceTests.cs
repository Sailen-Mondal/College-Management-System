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
    }
}
