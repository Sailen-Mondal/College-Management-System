// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Unit tests verifying ClosedXmlExcelExporter formula-injection sanitization and numeric preservation.

using ClosedXML.Excel;
using CMS.Business.Common;
using CMS.Business.Reporting;
using Xunit;

namespace CMS.Tests.Reporting
{
    public sealed class ClosedXmlExcelExporterTests
    {
        private readonly ClosedXmlExcelExporter _exporter = new();

        [Theory]
        [InlineData("=SUM(A1:A5)", "'=SUM(A1:A5)")]
        [InlineData("+cmd|'/C calc'!A0", "'+cmd|'/C calc'!A0")]
        [InlineData("-2+3", "'-2+3")]
        [InlineData("@SUM(1,2)", "'@SUM(1,2)")]
        [InlineData(" =HYPERLINK(\"http://example.com\")", "' =HYPERLINK(\"http://example.com\")")]
        [InlineData("\t=1+1", "'\t=1+1")]
        [InlineData("\r+1+1", "'\r+1+1")]
        [InlineData("Rahul Sharma", "Rahul Sharma")]
        public void SanitizeCellText_NeutralizesLeadingFormulaCharacters(string input, string expected)
        {
            var actual = _exporter.SanitizeCellText(input);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Export_SanitizesDangerousStringsWhilePreservingNegativeNumbers()
        {
            var request = new ExcelExportRequest
            {
                SheetName = "Fee:Report/2026*Test?LongNameOver31Chars",
                Title = "=1+1",
                Headers = new[] { "Student", "=FormulaHeader", "BalanceINR" },
                Rows = new IReadOnlyList<object?>[]
                {
                    new object?[] { "Sneha Roy", "+2+2", -1250.50m },
                    new object?[] { "@Priya", " =1+1", 45000 }
                }
            };

            var bytes = _exporter.Export(request);
            Assert.NotEmpty(bytes);

            using var stream = new MemoryStream(bytes);
            using var workbook = new XLWorkbook(stream);
            var worksheet = workbook.Worksheets.Single();

            Assert.True(worksheet.Name.Length <= 31);

            // ClosedXML represents a leading quote prefix via IncludeQuotePrefix=true and DataType=Text with HasFormula=false.
            var titleCell = worksheet.Cell(1, 1);
            Assert.False(titleCell.HasFormula);
            Assert.Equal(XLDataType.Text, titleCell.DataType);
            Assert.True(titleCell.Style.IncludeQuotePrefix);
            Assert.Equal("=1+1", titleCell.GetString());

            var formulaHeaderCell = worksheet.Cell(3, 2);
            Assert.False(formulaHeaderCell.HasFormula);
            Assert.Equal(XLDataType.Text, formulaHeaderCell.DataType);
            Assert.True(formulaHeaderCell.Style.IncludeQuotePrefix);
            Assert.Equal("=FormulaHeader", formulaHeaderCell.GetString());

            var plusCell = worksheet.Cell(4, 2);
            Assert.False(plusCell.HasFormula);
            Assert.Equal(XLDataType.Text, plusCell.DataType);
            Assert.True(plusCell.Style.IncludeQuotePrefix);
            Assert.Equal("+2+2", plusCell.GetString());

            var negativeNumericCell = worksheet.Cell(4, 3);
            Assert.Equal(XLDataType.Number, negativeNumericCell.DataType);
            Assert.Equal(-1250.50d, negativeNumericCell.GetDouble(), precision: 2);

            var atCell = worksheet.Cell(5, 1);
            Assert.False(atCell.HasFormula);
            Assert.Equal(XLDataType.Text, atCell.DataType);
            Assert.True(atCell.Style.IncludeQuotePrefix);
            Assert.Equal("@Priya", atCell.GetString());

            var leadingSpaceFormulaCell = worksheet.Cell(5, 2);
            Assert.False(leadingSpaceFormulaCell.HasFormula);
            Assert.Equal(XLDataType.Text, leadingSpaceFormulaCell.DataType);
            Assert.True(leadingSpaceFormulaCell.Style.IncludeQuotePrefix);
            Assert.Equal(" =1+1", leadingSpaceFormulaCell.GetString());
        }
    }
}
