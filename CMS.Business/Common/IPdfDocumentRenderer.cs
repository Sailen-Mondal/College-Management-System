// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Renderer-agnostic PDF generation contract (CR #1) decoupling business modules from QuestPDF.

namespace CMS.Business.Common
{
    public sealed class PdfDocumentRequest
    {
        public string Title { get; set; } = string.Empty;

        public string? Subtitle { get; set; }

        public string InstitutionName { get; set; } = "College Management System";

        public string? GeneratedBy { get; set; }

        public IReadOnlyList<string> BodyParagraphs { get; set; } = Array.Empty<string>();

        public IReadOnlyList<string> Columns { get; set; } = Array.Empty<string>();

        public IReadOnlyList<IReadOnlyList<string>> Rows { get; set; } = Array.Empty<IReadOnlyList<string>>();

        public string? FooterNote { get; set; }
    }

    public interface IPdfDocumentRenderer
    {
        byte[] RenderDocument(PdfDocumentRequest request);
    }
}
