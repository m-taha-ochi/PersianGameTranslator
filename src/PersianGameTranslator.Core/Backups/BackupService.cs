using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace PersianGameTranslator.Core.Backups;

/// <summary>
/// Creates and verifies a ZIP backup of explicitly selected files. It never modifies the source game.
/// </summary>
public sealed class BackupService
{
    private const long MinimumFreeSpaceReserve = 8L * 1024 * 1024;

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

        var files = selectedFiles.Select(Path.GetFullPath)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (files.Length == 0)
            throw new ArgumentException("هیچ فایلی برای پشتیبان‌گیری انتخاب نشده است.", nameof(selectedFiles));

        foreach (var file in files)
        {
            if (!IsSameOrChildPath(file, root) || !File.Exists(file))
                throw new InvalidOperationException($"فایل انتخاب‌شده معتبر نیست یا خارج از پوشه بازی است: {file}");
        }

        var sourceBytes = files.Sum(file => new FileInfo(file).Length);
        EnsureFreeSpace(destination, sourceBytes);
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

                    await using var source = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read);
                    var hash = await SHA256.HashDataAsync(source, cancellationToken);
                    var length = source.Length;
                    source.Position = 0;
                    await using (var target = entry.Open())
                        await source.CopyToAsync(target, cancellationToken);

                    entries.Add(new BackupFileEntry(relative, Convert.ToHexString(hash), length));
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

            await VerifyArchiveAsync(archivePath, entries, cancellationToken);
            return new BackupResult(archivePath, DateTimeOffset.UtcNow, entries);
        }
        catch
        {
            if (File.Exists(archivePath))
                File.Delete(archivePath);
            throw;
        }
    }

    private static void EnsureFreeSpace(string destination, long sourceBytes)
    {
        var volumeRoot = Path.GetPathRoot(destination);
        if (string.IsNullOrWhiteSpace(volumeRoot))
            throw new IOException("درایو محل ذخیره پشتیبان قابل شناسایی نیست.");

        var required = checked(sourceBytes + Math.Max(MinimumFreeSpaceReserve, sourceBytes / 10));
        var drive = new DriveInfo(volumeRoot);
        if (!drive.IsReady)
            throw new IOException("درایو محل ذخیره پشتیبان آماده نیست.");

        if (drive.AvailableFreeSpace < required)
        {
            var availableMb = drive.AvailableFreeSpace / 1024d / 1024d;
            var requiredMb = required / 1024d / 1024d;
            throw new IOException($"فضای خالی کافی برای پشتیبان وجود ندارد. فضای موجود: {availableMb:F0} مگابایت؛ فضای موردنیاز تقریبی: {requiredMb:F0} مگابایت.");
        }
    }

    private static async Task VerifyArchiveAsync(
        string archivePath,
        IReadOnlyList<BackupFileEntry> expectedFiles,
        CancellationToken cancellationToken)
    {
        using var archive = ZipFile.OpenRead(archivePath);
        var manifestEntry = archive.GetEntry("backup-info.json")
            ?? throw new InvalidDataException("فایل اطلاعات پشتیبان ایجاد نشد.");

        await using (var manifestStream = manifestEntry.Open())
        using (var manifest = await JsonDocument.ParseAsync(manifestStream, cancellationToken: cancellationToken))
        {
            if (!manifest.RootElement.TryGetProperty("Files", out var manifestFiles) ||
                manifestFiles.ValueKind != JsonValueKind.Array ||
                manifestFiles.GetArrayLength() != expectedFiles.Count)
                throw new InvalidDataException("فهرست فایل‌های داخل پشتیبان با فایل‌های انتخاب‌شده مطابقت ندارد.");
        }

        foreach (var expected in expectedFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var entryName = expected.RelativePath.Replace('\\', '/');
            var entry = archive.GetEntry(entryName)
                ?? throw new InvalidDataException($"فایل از پشتیبان جا افتاده است: {expected.RelativePath}");
            if (entry.Length != expected.Length)
                throw new InvalidDataException($"اندازه فایل داخل پشتیبان درست نیست: {expected.RelativePath}");

            await using var stream = entry.Open();
            var actualHash = Convert.ToHexString(await SHA256.HashDataAsync(stream, cancellationToken));
            if (!actualHash.Equals(expected.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"صحت فایل پشتیبان تأیید نشد: {expected.RelativePath}");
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