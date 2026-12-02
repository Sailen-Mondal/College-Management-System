// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: QuestPDF implementation of IPdfDocumentRenderer behind CR #1 license boundary.

using CMS.Business.Common;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CMS.Business.Reporting
{
    public sealed class QuestPdfDocumentRenderer : IPdfDocumentRenderer
    {
        static QuestPdfDocumentRenderer()
        {
            // CR #1: Verify client organization meets QuestPDF Community (< $1M USD annual revenue and non-government)
            // before production deployment; swap IPdfDocumentRenderer implementation cleanly if commercial terms apply.
            QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
        }

        public byte[] RenderDocument(PdfDocumentRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            var title = string.IsNullOrWhiteSpace(request.Title) ? "CMS Document" : request.Title;
            var institution = string.IsNullOrWhiteSpace(request.InstitutionName)
                ? "College Management System"
                : request.InstitutionName;

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(24, Unit.Point);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(style => style.FontSize(10).FontColor("#0F172A"));

                    page.Header().Column(header =>
                    {
                        header.Item().Text(institution).FontSize(11).SemiBold().FontColor("#334155");
                        header.Item().PaddingTop(2).Text(title).FontSize(16).Bold().FontColor("#0F172A");

                        if (!string.IsNullOrWhiteSpace(request.Subtitle))
                        {
                            header.Item().PaddingTop(2).Text(request.Subtitle).FontSize(10).FontColor("#475569");
                        }

                        header.Item().PaddingTop(8).LineHorizontal(1).LineColor("#CBD5E1");
                    });

                    page.Content().PaddingVertical(12).Column(content =>
                    {
                        foreach (var paragraph in request.BodyParagraphs)
                        {
                            content.Item().PaddingBottom(6).Text(paragraph ?? string.Empty);
                        }

                        if (request.Columns.Count > 0)
                        {
                            content.Item().PaddingTop(6).Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    for (var i = 0; i < request.Columns.Count; i++)
                                    {
                                        columns.RelativeColumn();
                                    }
                                });

                                table.Header(header =>
                                {
                                    foreach (var columnName in request.Columns)
                                    {
                                        header.Cell()
                                            .Background("#F1F5F9")
                                            .BorderBottom(1)
                                            .BorderColor("#CBD5E1")
                                            .Padding(6)
                                            .Text(columnName ?? string.Empty)
                                            .SemiBold()
                                            .FontSize(9);
                                    }
                                });

                                foreach (var row in request.Rows)
                                {
                                    for (var colIdx = 0; colIdx < request.Columns.Count; colIdx++)
                                    {
                                        var cellValue = colIdx < row.Count ? row[colIdx] ?? string.Empty : string.Empty;
                                        table.Cell()
                                            .BorderBottom(0.5f)
                                            .BorderColor("#E2E8F0")
                                            .Padding(6)
                                            .Text(cellValue)
                                            .FontSize(9);
                                    }
                                }
                            });
                        }
                    });

                    page.Footer().Column(footer =>
                    {
                        footer.Item().LineHorizontal(0.5f).LineColor("#CBD5E1");
                        footer.Item().PaddingTop(6).Row(row =>
                        {
                            var leftText = string.IsNullOrWhiteSpace(request.FooterNote)
                                ? $"Generated UTC: {DateTimeOffset.UtcNow:dd-MMM-yyyy HH:mm}"
                                : request.FooterNote;

                            row.RelativeItem().Text(leftText).FontSize(8).FontColor("#475569");
                            row.ConstantItem(120).AlignRight().Text(text =>
                            {
                                text.Span("Page ").FontSize(8).FontColor("#475569");
                                text.CurrentPageNumber().FontSize(8).FontColor("#475569");
                                text.Span(" of ").FontSize(8).FontColor("#475569");
                                text.TotalPages().FontSize(8).FontColor("#475569");
                            });
                        });
                    });
                });
            });

            return document.GeneratePdf();
        }
    }
}
