// Author: Anushka
// Date: 2026-12-02
// Purpose: Excel template generation, bulk import with validation report, and Excel export contract (FR-MST-05).

using CMS.Models.MasterData;

namespace CMS.Business.MasterData
{
    public interface IMasterBulkImportService
    {
        byte[] GenerateTemplate(string entityType);

        Task<MasterBulkImportResultDto> ImportAsync(
            string entityType,
            Stream xlsxStream,
            CancellationToken cancellationToken = default);

        Task<byte[]> ExportAsync(string entityType, CancellationToken cancellationToken = default);
    }
}
