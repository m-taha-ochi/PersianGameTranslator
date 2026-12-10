using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace PersianGameTranslator.Core.Backups;

/// <summary>
/// Restores only files listed in a verified backup manifest. All archive content is staged and
/// hash-checked before any game file is replaced. Existing files are retained for rollback.
/// </summary>
public sealed class RestoreService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public async Task<RestoreResult> RestoreAsync(
        string archivePath,
        string gameRoot,
        CancellationToken cancellationToken = default)
    {
        var archiveFullPath = Path.GetFullPath(archivePath);
        var root = Path.GetFullPath(gameRoot);
        if (!File.Exists(archiveFullPath))
            throw new FileNotFoundException("فایل بکاپ پیدا نشد.", archiveFullPath);
        if (!Directory.Exists(root))
            throw new DirectoryNotFoundException("پوشه مقصد بازی پیدا نشد.");

        var work = Path.Combine(Path.GetTempPath(), "PersianGameTranslator-Restore-" + Guid.NewGuid().ToString("N"));
        var staged = Path.Combine(work, "staged");
        var rollback = Path.Combine(work, "rollback");
        Directory.CreateDirectory(staged);
        Directory.CreateDirectory(rollback);

        var replaced = new List<(string Target, string? PreviousCopy)>();
        try
        {
            using (var file = new FileStream(archiveFullPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var archive = new ZipArchive(file, ZipArchiveMode.Read, leaveOpen: false))
            {
                var manifestEntry = archive.GetEntry("backup-info.json")
                    ?? throw new InvalidDataException("فایل اطلاعات بکاپ وجود ندارد.");
                await using var manifestStream = manifestEntry.Open();
                var manifest = await JsonSerializer.DeserializeAsync<BackupManifest>(manifestStream, JsonOptions, cancellationToken)
                    ?? throw new InvalidDataException("اطلاعات بکاپ معتبر نیست.");

                if (manifest.Files is null || manifest.Files.Count == 0)
                    throw new InvalidDataException("بکاپ فایل قابل‌بازگردانی ندارد.");

                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var item in manifest.Files)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var relative = ValidateRelativePath(item.RelativePath);
                    if (!seen.Add(relative))
                        throw new InvalidDataException("مسیر تکراری در فهرست بکاپ پیدا شد: " + relative);
                    if (item.Length < 0 || string.IsNullOrWhiteSpace(item.Sha256) || item.Sha256.Length != 64 || !item.Sha256.All(Uri.IsHexDigit))
                        throw new InvalidDataException("مشخصات فایل در بکاپ نامعتبر است: " + relative);

                    var entry = archive.GetEntry(relative.Replace('\\', '/'))
                        ?? throw new InvalidDataException("فایل در آرشیو وجود ندارد: " + relative);
                    if (entry.Length != item.Length)
                        throw new InvalidDataException("اندازه فایل با manifest مطابقت ندارد: " + relative);

                    await using var input = entry.Open();
                    var hash = Convert.ToHexString(await SHA256.HashDataAsync(input, cancellationToken));
                    if (!CryptographicOperations.FixedTimeEquals(
                            Convert.FromHexString(hash), Convert.FromHexString(item.Sha256)))
                        throw new InvalidDataException("هش فایل با manifest مطابقت ندارد: " + relative);

                    var stagedPath = GetContainedPath(staged, relative);
                    Directory.CreateDirectory(Path.GetDirectoryName(stagedPath)!);
                    await using var source = entry.Open();
                    await using var output = new FileStream(stagedPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                    await source.CopyToAsync(output, cancellationToken);
                }
            }

            foreach (var item in Directory.EnumerateFiles(staged, "*", SearchOption.AllDirectories))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var relative = Path.GetRelativePath(staged, item);
                var target = GetContainedPath(root, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                string? previous = null;
                if (File.Exists(target))
                {
                    previous = GetContainedPath(rollback, relative);
                    Directory.CreateDirectory(Path.GetDirectoryName(previous)!);
                    File.Copy(target, previous, overwrite: false);
                }

                replaced.Add((target, previous));
                var temporaryTarget = target + ".pgt-restore-" + Guid.NewGuid().ToString("N") + ".tmp";
                File.Copy(item, temporaryTarget, overwrite: false);
                File.Move(temporaryTarget, target, overwrite: true);
            }

            return new RestoreResult(replaced.Count, archiveFullPath, DateTimeOffset.UtcNow);
        }
        catch
        {
            foreach (var item in replaced.AsEnumerable().Reverse())
            {
                try
                {
                    if (item.PreviousCopy is not null && File.Exists(item.PreviousCopy))
                        File.Copy(item.PreviousCopy, item.Target, overwrite: true);
                    else if (File.Exists(item.Target))
                        File.Delete(item.Target);
                }
                catch { /* Preserve the original restore error; manual recovery files remain in temp. */ }
            }
            throw;
        }
        finally
        {
            try { if (Directory.Exists(work)) Directory.Delete(work, recursive: true); } catch { }
        }
    }

    private static string ValidateRelativePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || Path.IsPathRooted(path))
            throw new InvalidDataException("مسیر فایل در بکاپ معتبر نیست.");
        var normalized = path.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
        if (normalized.Split(Path.DirectorySeparatorChar).Any(part => part is "." or ".." or ""))
            throw new InvalidDataException("مسیر خارج از پوشه بازی در بکاپ رد شد.");
        return normalized;
    }

    private static string GetContainedPath(string root, string relative)
    {
        var fullRoot = Path.GetFullPath(root);
        var fullPath = Path.GetFullPath(Path.Combine(fullRoot, relative));
        var prefix = Path.TrimEndingDirectorySeparator(fullRoot) + Path.DirectorySeparatorChar;
        if (!fullPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("مسیر خارج از پوشه مجاز است.");
        return fullPath;
    }

    public sealed class BackupManifest
    {
        public BackupManifest() { }
        public List<BackupFileEntry> Files { get; set; } = [];
    }
}

public sealed record RestoreResult(int RestoredFiles, string ArchivePath, DateTimeOffset RestoredAt);
