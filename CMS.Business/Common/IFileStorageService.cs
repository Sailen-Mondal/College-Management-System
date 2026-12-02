// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Out-of-web-root file storage abstraction for validated uploads and generated artifacts.

namespace CMS.Business.Common
{
    public sealed class StoredFileMetadata
    {
        public string StorageKey { get; set; } = string.Empty;

        public string OriginalFileName { get; set; } = string.Empty;

        public string ContentType { get; set; } = "application/octet-stream";

        public long SizeBytes { get; set; }

        public string Sha256Hex { get; set; } = string.Empty;
    }

    public interface IFileStorageService
    {
        Task<StoredFileMetadata> SaveAsync(
            Stream content,
            string originalFileName,
            string contentType,
            string moduleFolder,
            CancellationToken cancellationToken = default);

        Task<Stream?> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default);

        Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default);
    }
}
