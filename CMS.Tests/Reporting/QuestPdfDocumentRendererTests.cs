// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Smoke unit tests verifying QuestPdfDocumentRenderer outputs valid %PDF- bytes.

using System.Text;
using CMS.Business.Common;
using CMS.Business.Reporting;
using Xunit;

namespace CMS.Tests.Reporting
{
    public sealed class QuestPdfDocumentRendererTests
    {
        [Fact]
        public void RenderDocument_ProducesValidPdfSignatureBytes()
        {
            var renderer = new QuestPdfDocumentRenderer();
            var request = new PdfDocumentRequest
            {
                InstitutionName = "Bengal Institute of Technology",
                Title = "Bonafide Student Certificate",
                Subtitle = "Academic Year 2026-27",
                BodyParagraphs = new[]
                {
                    "This certifies that Amit Kumar (Enrolment: BIT/2026/0012) is a bonafide student."
                },
                Columns = new[] { "Fee Head", "Amount (INR)", "Status" },
                Rows = new IReadOnlyList<string>[]
                {
                    new[] { "Tuition Fee", "45,000.00", "Paid" },
                    new[] { "Library Deposit", "5,000.00", "Paid" }
                },
                FooterNote = "Issued on 02-Dec-2026 | Kolkata"
            };

            var pdfBytes = renderer.RenderDocument(request);

            Assert.NotNull(pdfBytes);
            Assert.True(pdfBytes.Length > 200);
            var header = Encoding.ASCII.GetString(pdfBytes, 0, 5);
            Assert.Equal("%PDF-", header);
        }
    }
}
