// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Antivirus malware scanning abstraction (AMSI on Windows / ClamAV on Linux) for FR-ADM-02 uploads.

namespace CMS.Business.Common
{
    public sealed class AntivirusScanResult
    {
        public bool IsClean { get; set; }

        public string EngineName { get; set; } = string.Empty;

        public string? ThreatName { get; set; }
    }

    public interface IAntivirusScanner
    {
        Task<AntivirusScanResult> ScanAsync(
            Stream content,
            string fileName,
            CancellationToken cancellationToken = default);
    }
}
