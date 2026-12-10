using System.Text;
using CUE4Parse.FileProvider;
using CUE4Parse.UE4.Localization;
using CUE4Parse.UE4.Readers;
using CUE4Parse.UE4.Versions;

namespace PersianGameTranslator.Core.Games;

public sealed record UnrealPakExtractionResult(
    string OutputDirectory,
    int ArchivesDiscovered,
    int FilesDiscovered,
    int TextFilesExtracted,
    long BytesExtracted,
    IReadOnlyList<string> Warnings);

/// <summary>
/// Read-only extraction of text-like resources and Unreal .locres localization tables
/// from Unreal Engine PAK/IoStore containers. Original game archives are never modified.
/// </summary>
public sealed class UnrealPakTextExtractor
{
    private static readonly HashSet<string> TextExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".txt", ".json", ".ini", ".cfg", ".csv", ".tsv", ".xml", ".yaml", ".yml",
        ".po", ".pot", ".rpy", ".strings", ".html", ".htm"
    };

    private const int MaxFiles = 100_000;
    private const long MaxSingleFileBytes = 20 * 1024 * 1024;
    private const long MaxTotalBytes = 1024L * 1024 * 1024;

    public Task<UnrealPakExtractionResult> ExtractTextFilesAsync(
        string gameDirectory,
        string outputDirectory,
        CancellationToken cancellationToken = default)
    {
        return Task.Run(() => Extract(gameDirectory, outputDirectory, cancellationToken), cancellationToken);
    }

    private static UnrealPakExtractionResult Extract(
        string gameDirectory,
        string outputDirectory,
        CancellationToken cancellationToken)
    {
        var root = Path.GetFullPath(gameDirectory);
        var output = Path.GetFullPath(outputDirectory);
        if (!Directory.Exists(root))
            throw new DirectoryNotFoundException("پوشه بازی پیدا نشد.");
        if (IsSameOrChild(output, root))
            throw new InvalidOperationException("پوشه استخراج باید خارج از پوشه نصب بازی باشد.");

        Directory.CreateDirectory(output);
        var warnings = new List<string>();
        var archiveCount = Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories)
            .Count(path => Path.GetExtension(path).Equals(".pak", StringComparison.OrdinalIgnoreCase) ||
                           Path.GetExtension(path).Equals(".utoc", StringComparison.OrdinalIgnoreCase));

        using var provider = new DefaultFileProvider(
            root, SearchOption.AllDirectories, new VersionContainer(), StringComparer.OrdinalIgnoreCase);

        try
        {
            provider.Initialize();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
        {
            throw new InvalidDataException(
                "CUE4Parse نتوانست آرشیوهای بازی را باز کند. اگر PAK رمزگذاری شده باشد، کلید معتبر بازی لازم است. جزئیات: " + ex.Message, ex);
        }

        var files = provider.Files.Values
            .Where(file => !file.IsHidden &&
                (TextExtensions.Contains("." + file.Extension.TrimStart('.')) ||
                 file.Extension.Equals("locres", StringComparison.OrdinalIgnoreCase)))
            .OrderBy(file => file.Path, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (files.Length > MaxFiles)
            warnings.Add($"فقط {MaxFiles:N0} فایل اول بررسی می‌شود؛ سقف ایمنی تعداد فایل‌ها فعال شد.");

        var extracted = 0;
        long totalBytes = 0;
        foreach (var file in files.Take(MaxFiles))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (file.Size <= 0 || file.Size > MaxSingleFileBytes)
                continue;
            if (totalBytes + file.Size > MaxTotalBytes)
            {
                warnings.Add("سقف یک گیگابایت برای استخراج فعال شد؛ ادامه فایل‌ها انجام نشد.");
                break;
            }

            try
            {
                var bytes = file.Read();
                var isLocRes = file.Extension.Equals("locres", StringComparison.OrdinalIgnoreCase);
                byte[] outputBytes;

                if (isLocRes)
                {
                    using var archive = new FByteArchive(file.Path, bytes, provider.Versions);
                    var resource = new FTextLocalizationResource(archive);
                    var builder = new StringBuilder();
                    builder.AppendLine("namespace\tkey\tsource_text");
                    foreach (var ns in resource.Entries.OrderBy(x => x.Key.Str, StringComparer.Ordinal))
                    {
                        foreach (var entry in ns.Value.OrderBy(x => x.Key.Str, StringComparer.Ordinal))
                        {
                            builder.Append(EscapeTsv(ns.Key.Str)).Append('\t')
                                .Append(EscapeTsv(entry.Key.Str)).Append('\t')
                                .Append(EscapeTsv(entry.Value.LocalizedString)).AppendLine();
                        }
                    }
                    outputBytes = new UTF8Encoding(false).GetBytes(builder.ToString());
                }
                else
                {
                    if (!LooksLikeText(bytes))
                        continue;
                    outputBytes = bytes;
                }

                var relative = NormalizeVirtualPath(file.Path);
                if (relative is null)
                {
                    warnings.Add("یک مسیر نامعتبر داخل آرشیو نادیده گرفته شد.");
                    continue;
                }

                // Preserve the exact source binary beside its editable TSV for version-safe write-back.
                var outputRelative = isLocRes ? relative + ".tsv" : relative;
                var target = Path.GetFullPath(Path.Combine(output, outputRelative));
                var originalTarget = isLocRes ? target + ".original.locres" : null;
                if (!IsSameOrChild(target, output) ||
                    (originalTarget is not null && !IsSameOrChild(originalTarget, output)))
                {
                    warnings.Add("مسیر خارج از پوشه خروجی رد شد: " + file.Path);
                    continue;
                }

                var requiredBytes = outputBytes.LongLength + (isLocRes ? bytes.LongLength : 0);
                if (outputBytes.LongLength > MaxSingleFileBytes || bytes.LongLength > MaxSingleFileBytes ||
                    totalBytes + requiredBytes > MaxTotalBytes)
                {
                    warnings.Add("خروجی از سقف ایمنی اندازه عبور کرد و نادیده گرفته شد: " + file.Path);
                    continue;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                if (File.Exists(target) || (originalTarget is not null && File.Exists(originalTarget)))
                {
                    warnings.Add("فایل هم‌نام از چند آرشیو پیدا شد؛ نسخه اول نگه داشته شد: " + outputRelative);
                    continue;
                }

                var nonce = Guid.NewGuid().ToString("N");
                var tempTarget = target + "." + nonce + ".tmp";
                var tempOriginal = originalTarget is null ? null : originalTarget + "." + nonce + ".tmp";
                try
                {
                    if (tempOriginal is not null) File.WriteAllBytes(tempOriginal, bytes);
                    File.WriteAllBytes(tempTarget, outputBytes);
                    if (tempOriginal is not null) File.Move(tempOriginal, originalTarget!);
                    File.Move(tempTarget, target);
                }
                finally
                {
                    if (File.Exists(tempTarget)) File.Delete(tempTarget);
                    if (tempOriginal is not null && File.Exists(tempOriginal)) File.Delete(tempOriginal);
                    if (originalTarget is not null && !File.Exists(target) && File.Exists(originalTarget)) File.Delete(originalTarget);
                }
                extracted++;
                totalBytes += requiredBytes;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                warnings.Add($"استخراج {file.Path} ناموفق بود: {ex.Message}");
            }
        }

        if (files.Length == 0)
            warnings.Add("فایل متنی یا منبع Localization با پسوندهای پشتیبانی‌شده در آرشیوها پیدا نشد.");
        if (archiveCount == 0)
            warnings.Add("در پوشه انتخاب‌شده فایل PAK یا IoStore پیدا نشد.");

        return new UnrealPakExtractionResult(
            output, archiveCount, provider.Files.Count, extracted, totalBytes, warnings);
    }

    private static string EscapeTsv(string? value) =>
        (value ?? string.Empty).Replace("\\", "\\\\")
            .Replace("\t", "\\t").Replace("\r", "\\r").Replace("\n", "\\n");

    private static bool LooksLikeText(byte[] bytes)
    {
        if (bytes.Length == 0) return false;
        if (bytes.AsSpan().IndexOf((byte)0) >= 0) return false;
        try
        {
            var encoding = bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE
                ? Encoding.Unicode
                : bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF
                    ? Encoding.BigEndianUnicode
                    : new UTF8Encoding(false, true);
            _ = encoding.GetString(bytes);
            return true;
        }
        catch (DecoderFallbackException)
        {
            return false;
        }
    }

    private static string? NormalizeVirtualPath(string path)
    {
        var normalized = path.Replace('\\', '/').TrimStart('/');
        var parts = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0 || parts.Any(part => part is "." or ".." || part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0))
            return null;
        return Path.Combine(parts);
    }

    private static bool IsSameOrChild(string candidate, string parent)
    {
        var fullParent = Path.TrimEndingDirectorySeparator(Path.GetFullPath(parent));
        var fullCandidate = Path.GetFullPath(candidate);
        return fullCandidate.Equals(fullParent, StringComparison.OrdinalIgnoreCase) ||
               fullCandidate.StartsWith(fullParent + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }
}
