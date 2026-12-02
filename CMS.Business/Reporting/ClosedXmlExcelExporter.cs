// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: ClosedXML (MIT) Excel exporter with OWASP formula-injection sanitization and deterministic widths.

using ClosedXML.Excel;
using CMS.Business.Common;

namespace CMS.Business.Reporting
{
    public sealed class ClosedXmlExcelExporter : IExcelExporter
    {
        private static readonly char[] FormulaTriggerChars = { '=', '+', '-', '@', '\t', '\r' };
        private static readonly char[] InvalidSheetChars = { ':', '\\', '/', '?', '*', '[', ']' };

        public byte[] Export(ExcelExportRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            using var workbook = new XLWorkbook();
            var sheetName = SanitizeSheetName(request.SheetName);
            var worksheet = workbook.Worksheets.Add(sheetName);

            var currentRow = 1;
            var columnWidths = new Dictionary<int, int>();

            if (!string.IsNullOrWhiteSpace(request.Title))
            {
                var safeTitle = SanitizeCellText(request.Title);
                worksheet.Cell(currentRow, 1).Value = safeTitle;
                worksheet.Cell(currentRow, 1).Style.Font.Bold = true;
                worksheet.Cell(currentRow, 1).Style.Font.FontSize = 13;
                currentRow += 2;
            }

            if (request.Headers.Count > 0)
            {
                for (var col = 0; col < request.Headers.Count; col++)
                {
                    var safeHeader = SanitizeCellText(request.Headers[col]);
                    var cell = worksheet.Cell(currentRow, col + 1);
                    cell.Value = safeHeader;
                    cell.Style.Font.Bold = true;
                    cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#F1F5F9");

                    TrackWidth(columnWidths, col + 1, safeHeader.Length);
                }

                currentRow++;
            }

            foreach (var row in request.Rows)
            {
                for (var col = 0; col < row.Count; col++)
                {
                    var cell = worksheet.Cell(currentRow, col + 1);
                    var raw = row[col];
                    WriteSafeCellValue(cell, raw);

                    var textLength = raw?.ToString()?.Length ?? 0;
                    TrackWidth(columnWidths, col + 1, textLength);
                }

                currentRow++;
            }

            // Use explicit deterministic widths so Linux containers never fail when system fonts are absent.
            foreach (var pair in columnWidths)
            {
                worksheet.Column(pair.Key).Width = Math.Clamp(pair.Value + 4, 12, 48);
            }

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        public string SanitizeCellText(string? value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            var trimmedStart = value.TrimStart(' ');
            if (value.IndexOfAny(FormulaTriggerChars) == 0
                || (trimmedStart.Length > 0 && trimmedStart.IndexOfAny(FormulaTriggerChars) == 0))
            {
                return "'" + value;
            }

            return value;
        }

        private void WriteSafeCellValue(IXLCell cell, object? value)
        {
            switch (value)
            {
                case null:
                    cell.Value = Blank.Value;
                    break;
                case bool b:
                    cell.Value = b;
                    break;
                case byte b:
                    cell.Value = b;
                    break;
                case sbyte sb:
                    cell.Value = sb;
                    break;
                case short s:
                    cell.Value = s;
                    break;
                case ushort us:
                    cell.Value = us;
                    break;
                case int i:
                    cell.Value = i;
                    break;
                case uint ui:
                    cell.Value = ui;
                    break;
                case long l:
                    cell.Value = l;
                    break;
                case ulong ul:
                    cell.Value = ul;
                    break;
                case float f:
                    cell.Value = f;
                    break;
                case double d:
                    cell.Value = d;
                    break;
                case decimal dec:
                    cell.Value = dec;
                    break;
                case DateTime dt:
                    cell.Value = dt;
                    cell.Style.DateFormat.Format = "dd-MMM-yyyy";
                    break;
                case DateTimeOffset dto:
                    cell.Value = dto.UtcDateTime;
                    cell.Style.DateFormat.Format = "dd-MMM-yyyy";
                    break;
                default:
                    cell.Value = SanitizeCellText(value.ToString());
                    break;
            }
        }

        private static string SanitizeSheetName(string? sheetName)
        {
            var cleaned = string.IsNullOrWhiteSpace(sheetName) ? "Export" : sheetName.Trim();
            foreach (var invalid in InvalidSheetChars)
            {
                cleaned = cleaned.Replace(invalid, '_');
            }

            return cleaned.Length > 31 ? cleaned[..31] : cleaned;
        }

        private static void TrackWidth(Dictionary<int, int> widths, int columnIndex, int length)
        {
            if (!widths.TryGetValue(columnIndex, out var current) || length > current)
            {
                widths[columnIndex] = length;
            }
        }
    }
}
