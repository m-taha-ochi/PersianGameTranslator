using System.Security.Cryptography;

namespace PersianGameTranslator.Core.Games;

/// <summary>
/// Safely applies edited loose text resources from a workspace to a game folder.
/// Packed archives and binary formats are deliberately not supported.
/// </summary>
public sealed class LooseTextWriter
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".txt", ".json", ".ini", ".cfg", ".xml", ".csv", ".tsv", ".po", ".pot",
        ".yaml", ".yml", ".toml", ".strings", ".rpy", ".html", ".htm"
    };

    private const long MaxFileBytes = 5 * 1024 * 1024;

    public async Task<int> ApplyAsync(
        string gameRoot,
        string workspaceRoot,
        IEnumerable<string> relativePaths,
        CancellationToken cancellationToken = default)
    {
        var root = Path.GetFullPath(gameRoot);
        var workspace = Path.GetFullPath(workspaceRoot);
        if (!Directory.Exists(root) || !Directory.Exists(workspace))
            throw new DirectoryNotFoundException("پوشه بازی یا فضای کاری پیدا نشد.");
        if (IsSameOrChild(workspace, root) || IsSameOrChild(root, workspace))
            throw new InvalidOperationException("فضای کاری و پوشه بازی نباید داخل یکدیگر باشند.");

        var changes = new List<(string Source, string Target, string Temp, string Rollback)>();
        var work = Path.Combine(Path.GetTempPath(), "PGT-Writer-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(work);
        try
        {
            foreach (var relative in relativePaths.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var normalized = relative.Replace('\\', '/').TrimStart('/');
                var parts = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0 || parts.Any(p => p is "." or ".."))
                    throw new InvalidDataException("مسیر فایل ترجمه نامعتبر است.");

                var extension = Path.GetExtension(normalized);
                if (!AllowedExtensions.Contains(extension))
                    throw new NotSupportedException("این Writer فقط فایل‌های متنی مستقل را پشتیبانی می‌کند: " + extension);

                var source = Path.GetFullPath(Path.Combine(workspace, Path.Combine(parts)));
                var target = Path.GetFullPath(Path.Combine(root, Path.Combine(parts)));
                if (!IsSameOrChild(source, workspace) || !IsSameOrChild(target, root))
                    throw new InvalidDataException("مسیر فایل از محدوده مجاز خارج شده است.");
                if (!File.Exists(source) || !File.Exists(target))
                    throw new FileNotFoundException("فایل مبدأ یا نسخه اصلی بازی پیدا نشد.", relative);
                RejectReparsePoints(workspace, source);
                RejectReparsePoints(root, target);

                var sourceInfo = new FileInfo(source);
                if (sourceInfo.Length == 0 || sourceInfo.Length > MaxFileBytes)
                    throw new InvalidDataException("اندازه فایل خارج از محدوده مجاز است: " + relative);
                var targetInfo = new FileInfo(target);
                if (targetInfo.Length > MaxFileBytes)
                    throw new InvalidDataException("فایل اصلی بزرگ‌تر از سقف Writer است: " + relative);

                var sourceHash = await HashAsync(source, cancellationToken);
                var targetHash = await HashAsync(target, cancellationToken);
                if (sourceHash.Equals(targetHash, StringComparison.OrdinalIgnoreCase))
                    continue;

                var temp = Path.Combine(Path.GetDirectoryName(target)!, ".pgt-" + Guid.NewGuid().ToString("N") + ".tmp");
                var rollback = Path.Combine(work, changes.Count.ToString("D6") + ".bak");
                await using (var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read))
                await using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    await input.CopyToAsync(output, cancellationToken);
                File.Copy(target, rollback, overwrite: false);
                if (!(await HashAsync(temp, cancellationToken)).Equals(sourceHash, StringComparison.OrdinalIgnoreCase))
                    throw new IOException("صحت فایل آماده نصب تأیید نشد: " + relative);
                changes.Add((source, target, temp, rollback));
            }

            var applied = new List<(string Target, string Rollback)>();
            try
            {
                foreach (var change in changes)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    File.Move(change.Temp, change.Target, overwrite: true);
                    applied.Add((change.Target, change.Rollback));
                }
            }
            catch
            {
                foreach (var item in applied.AsEnumerable().Reverse())
                    File.Copy(item.Rollback, item.Target, overwrite: true);
                throw;
            }

            return changes.Count;
        }
        finally
        {
            foreach (var change in changes)
                if (File.Exists(change.Temp)) File.Delete(change.Temp);
            if (Directory.Exists(work)) Directory.Delete(work, recursive: true);
        }
    }

    private static async Task<string> HashAsync(string path, CancellationToken token)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Convert.ToHexString(await SHA256.HashDataAsync(stream, token));
    }

    private static bool IsSameOrChild(string candidate, string parent)
    {
        var p = Path.TrimEndingDirectorySeparator(Path.GetFullPath(parent));
        var c = Path.GetFullPath(candidate);
        return c.Equals(p, StringComparison.OrdinalIgnoreCase) ||
               c.StartsWith(p + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    private static void RejectReparsePoints(string root, string file)
    {
        var current = Path.GetFullPath(file);
        var basePath = Path.GetFullPath(root);
        while (!current.Equals(basePath, StringComparison.OrdinalIgnoreCase))
        {
            if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidOperationException("مسیر دارای لینک یا reparse point است و برای نصب امن رد شد.");
            current = Path.GetDirectoryName(current)
                ?? throw new InvalidDataException("مسیر فایل نامعتبر است.");
        }
    }
}
