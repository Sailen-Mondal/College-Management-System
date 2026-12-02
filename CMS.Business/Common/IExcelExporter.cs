// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Excel export contract with mandatory CSV/spreadsheet formula-injection sanitization support.

namespace CMS.Business.Common
{
    public sealed class ExcelExportRequest
    {
        public string SheetName { get; set; } = "Export";

        public string? Title { get; set; }

        public IReadOnlyList<string> Headers { get; set; } = Array.Empty<string>();

        public IReadOnlyList<IReadOnlyList<object?>> Rows { get; set; } = Array.Empty<IReadOnlyList<object?>>();
    }

    public interface IExcelExporter
    {
        byte[] Export(ExcelExportRequest request);

        string SanitizeCellText(string? value);
    }
}
