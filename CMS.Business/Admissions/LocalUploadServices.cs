// Author: Anushka
// Date: 2026-12-03
// Purpose: Local quarantine disk storage and magic-byte malware/format validation implementing IFileStorageService & IAntivirusScanner (FR-ADM-02).

using System.Security.Cryptography;
using CMS.Business.Common;

namespace CMS.Business.Admissions
{
    public sealed class LocalDiskFileStorageService : IFileStorageService
    {
        private readonly string _rootDirectory;

        public LocalDiskFileStorageService()
        {
            _rootDirectory = Path.Combine(AppContext.BaseDirectory, "App_Data", "QuarantineUploads");
            Directory.CreateDirectory(_rootDirectory);
        }

        public async Task<StoredFileMetadata> SaveAsync(
            Stream content,
            string originalFileName,
            string contentType,
            string moduleFolder,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(content);
            var safeFolder = string.Concat((moduleFolder ?? "general").Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_'));
            var folderPath = Path.Combine(_rootDirectory, safeFolder);
            Directory.CreateDirectory(folderPath);

            var ext = Path.GetExtension(originalFileName ?? string.Empty).ToLowerInvariant();
            var randomName = Guid.NewGuid().ToString("N") + ext;
            var fullPath = Path.Combine(folderPath, randomName);

            using var sha = SHA256.Create();
            await using var ms = new MemoryStream();
            await content.CopyToAsync(ms, cancellationToken).ConfigureAwait(false);
            var bytes = ms.ToArray();
            var hashHex = Convert.ToHexString(sha.ComputeHash(bytes));

            await File.WriteAllBytesAsync(fullPath, bytes, cancellationToken).ConfigureAwait(false);

            return new StoredFileMetadata
            {
                StorageKey = Path.Combine(safeFolder, randomName),
                OriginalFileName = Path.GetFileName(originalFileName ?? "upload"),
                ContentType = contentType,
                SizeBytes = bytes.LongLength,
                Sha256Hex = hashHex
            };
        }

        public Task<Stream?> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default)
        {
            var fullPath = Path.GetFullPath(Path.Combine(_rootDirectory, storageKey));
            if (!fullPath.StartsWith(_rootDirectory, StringComparison.OrdinalIgnoreCase) || !File.Exists(fullPath))
            {
                return Task.FromResult<Stream?>(null);
            }

            Stream stream = File.OpenRead(fullPath);
            return Task.FromResult<Stream?>(stream);
        }

        public Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
        {
            var fullPath = Path.GetFullPath(Path.Combine(_rootDirectory, storageKey));
            if (fullPath.StartsWith(_rootDirectory, StringComparison.OrdinalIgnoreCase) && File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
            return Task.CompletedTask;
        }
    }

    public sealed class MagicByteAntivirusScanner : IAntivirusScanner
    {
        public async Task<AntivirusScanResult> ScanAsync(Stream content, string fileName, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(content);
            var header = new byte[8];
            var originalPos = content.CanSeek ? content.Position : 0;
            var read = await content.ReadAsync(header.AsMemory(0, 8), cancellationToken).ConfigureAwait(false);
            if (content.CanSeek)
            {
                content.Position = originalPos;
            }

            var ext = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
            var validPdf = ext == ".pdf" && read >= 4 && header[0] == 0x25 && header[1] == 0x50 && header[2] == 0x44 && header[3] == 0x46;
            var validJpg = (ext == ".jpg" || ext == ".jpeg") && read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
            var validPng = ext == ".png" && read >= 4 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47;

            if (!validPdf && !validJpg && !validPng)
            {
                return new AntivirusScanResult
                {
                    IsClean = false,
                    EngineName = "MagicByteGuard",
                    ThreatName = "InvalidFileSignatureOrDisallowedExtension"
                };
            }

            return new AntivirusScanResult
            {
                IsClean = true,
                EngineName = "MagicByteGuard"
            };
        }
    }
}
