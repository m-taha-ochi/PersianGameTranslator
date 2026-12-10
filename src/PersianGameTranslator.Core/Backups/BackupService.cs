using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace PersianGameTranslator.Core.Backups;

/// <summary>
/// Creates a ZIP backup of explicitly selected files. It does not modify the source game.
/// </summary>
public sealed class BackupService
{
    public async Task<BackupResult> CreateAsync(
        string gameRoot,
        IEnumerable<string> selectedFiles,
        string backupDirectory,
        CancellationToken cancellationToken = default)
    {
        var root = Path.GetFullPath(gameRoot);
        var destination = Path.GetFullPath(backupDirectory);

        if (!Directory.Exists(root))
            throw new DirectoryNotFoundException("پوشه بازی پیدا نشد.");

        if (IsSameOrChildPath(destination, root))
            throw new InvalidOperationException("محل بکاپ باید خارج از پوشه نصب بازی باشد.");

        var files = selectedFiles.Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (files.Length == 0)
            throw new ArgumentException("هیچ فایلی برای پشتیبان‌گیری انتخاب نشده است.", nameof(selectedFiles));

        foreach (var file in files)
        {
            if (!IsSameOrChildPath(file, root) || !File.Exists(file))
                throw new InvalidOperationException($"فایل انتخاب‌شده معتبر نیست یا خارج از پوشه بازی است: {file}");
        }

        Directory.CreateDirectory(destination);
        var archivePath = Path.Combine(destination, $"backup-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.zip");
        var entries = new List<BackupFileEntry>();

        try
        {
            await using (var output = new FileStream(archivePath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
            using (var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: false))
            {
                foreach (var file in files)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var relative = Path.GetRelativePath(root, file);
                    var entry = archive.CreateEntry(relative.Replace('\\', '/'), CompressionLevel.Optimal);

                    await using (var source = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read))
                    await using (var target = entry.Open())
                    {
                        var hash = await SHA256.HashDataAsync(source, cancellationToken);
                        var length = source.Length;
                        source.Position = 0;
                        await source.CopyToAsync(target, cancellationToken);
                        entries.Add(new BackupFileEntry(relative, Convert.ToHexString(hash), length));
                    }
                }

                var manifest = archive.CreateEntry("backup-info.json", CompressionLevel.Optimal);
                await using var manifestStream = manifest.Open();
                await JsonSerializer.SerializeAsync(manifestStream, new
                {
                    CreatedAt = DateTimeOffset.UtcNow,
                    GameRoot = root,
                    Files = entries
                }, new JsonSerializerOptions { WriteIndented = true }, cancellationToken);
            }

            return new BackupResult(archivePath, DateTimeOffset.UtcNow, entries);
        }
        catch
        {
            if (File.Exists(archivePath))
                File.Delete(archivePath);
            throw;
        }
    }

    private static bool IsSameOrChildPath(string candidate, string parent)
    {
        var normalizedParent = Path.TrimEndingDirectorySeparator(Path.GetFullPath(parent));
        var normalizedCandidate = Path.GetFullPath(candidate);
        return normalizedCandidate.Equals(normalizedParent, StringComparison.OrdinalIgnoreCase) ||
               normalizedCandidate.StartsWith(normalizedParent + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }
}
