# Reporting (`CMS.Business/Reporting`)

## Overview
Provides shared document generation adapters implementing `IExcelExporter` via ClosedXML (`ClosedXmlExcelExporter`) and `IPdfDocumentRenderer` via QuestPDF (`QuestPdfDocumentRenderer`) under the CR #1 Community license boundary.

## Interface
- `[ClosedXmlExcelExporter.cs:ClosedXmlExcelExporter]`: Sealed `IExcelExporter` implementation (`Export`, `SanitizeCellText`).
- `[QuestPdfDocumentRenderer.cs:QuestPdfDocumentRenderer]`: Sealed `IPdfDocumentRenderer` implementation (`RenderDocument`, plus static constructor setting `QuestPDF.Settings.License`).
- Subdirectories: None.

## Invariants
- `[ClosedXmlExcelExporter.cs:Export]` & `[QuestPdfDocumentRenderer.cs:RenderDocument]`: Throw `ArgumentNullException` if `request` is null.
- `[ClosedXmlExcelExporter.cs:SanitizeCellText]`: Prefixes `'` on values whose raw or leading-space-trimmed text begins with `=`, `+`, `-`, `@`, `\t`, or `\r` to prevent spreadsheet formula injection.
- `[ClosedXmlExcelExporter.cs:Export]`: Sanitizes worksheet names (replacing `:`, `\`, `/`, `?`, `*`, `[`, `]` with `_`, capping at 31 chars, defaulting blank to `"Export"`), formats `DateTime`/`DateTimeOffset` as `"dd-MMM-yyyy"`, and clamps deterministic column widths to `[12, 48]`.
- `[QuestPdfDocumentRenderer.cs:RenderDocument]`: Defaults blank `Title`, `InstitutionName`, and `FooterNote`, renders A4 portrait with 24pt margins, and safely pads/indexes missing or null table cells to `string.Empty`.

## Side Effects
- `[QuestPdfDocumentRenderer.cs]`: Static constructor sets global `QuestPDF.Settings.License = LicenseType.Community`.
- Both adapters perform purely in-memory serialization (`MemoryStream` -> `byte[]`); no DB, disk, or network calls.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
