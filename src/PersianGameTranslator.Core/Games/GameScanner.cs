using System.Text.Json;
using System.Text.Json.Serialization;

namespace PersianGameTranslator.Core.Games;

/// <summary>
/// Read-only heuristic scanner. It never edits, extracts, or launches game files.
/// </summary>
public sealed class GameScanner
{
    private static readonly string[] ExecutableFolders =
    [
        Path.Combine("Binaries", "Win64"),
        Path.Combine("Binaries", "Win32")
    ];

    public async Task<GameScanResult> ScanAsync(string rootPath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rootPath))
            throw new ArgumentException("مسیر پوشه بازی مشخص نشده است.", nameof(rootPath));

        var root = Path.GetFullPath(rootPath);
        if (!Directory.Exists(root))
            throw new DirectoryNotFoundException($"پوشه بازی پیدا نشد: {root}");

        cancellationToken.ThrowIfCancellationRequested();

        var warnings = new List<string>();
        var projectFiles = Directory.EnumerateFiles(root, "*.uproject", SearchOption.TopDirectoryOnly).ToArray();
        string? projectFile = projectFiles.FirstOrDefault();
        string? projectName = projectFile is null ? null : Path.GetFileNameWithoutExtension(projectFile);
        string? engineVersion = null;

        if (projectFiles.Length > 1)
            warnings.Add("چند فایل .uproject در ریشه پیدا شد؛ اولین مورد برای شناسایی انتخاب شد.");

        if (projectFile is not null)
        {
            try
            {
                await using var stream = File.OpenRead(projectFile);
                var metadata = await JsonSerializer.DeserializeAsync<UProjectMetadata>(
                    stream, cancellationToken: cancellationToken);
                engineVersion = metadata?.EngineAssociation;
            }
            catch (JsonException)
            {
                warnings.Add("فایل .uproject وجود دارد، اما محتوای JSON آن قابل‌خواندن نبود.");
            }
            catch (IOException ex)
            {
                warnings.Add($"خواندن اطلاعات پروژه ناموفق بود: {ex.Message}");
            }
        }

        var binaries = ExecutableFolders
            .Select(folder => Path.Combine(root, folder))
            .Where(Directory.Exists)
            .SelectMany(folder => Directory.EnumerateFiles(folder, "*.exe", SearchOption.TopDirectoryOnly))
            .ToArray();

        var hasPak = Directory.Exists(Path.Combine(root, "Content", "Paks")) &&
                     Directory.EnumerateFiles(Path.Combine(root, "Content", "Paks"), "*.pak", SearchOption.TopDirectoryOnly).Any();

        var hasIoStore = Directory.Exists(Path.Combine(root, "Content", "Paks")) &&
                         (Directory.EnumerateFiles(Path.Combine(root, "Content", "Paks"), "*.ucas", SearchOption.TopDirectoryOnly).Any() ||
                          Directory.EnumerateFiles(Path.Combine(root, "Content", "Paks"), "*.utoc", SearchOption.TopDirectoryOnly).Any());

        var looksLikeUnreal = projectFile is not null ||
                              Directory.Exists(Path.Combine(root, "Engine", "Binaries")) ||
                              Directory.Exists(Path.Combine(root, "Content", "Paks"));

        if (projectFile is null && looksLikeUnreal)
            warnings.Add("ساختار بازی شبیه Unreal است، اما فایل .uproject در ریشه وجود ندارد؛ تشخیص قطعی نیست.");

        if (hasPak || hasIoStore)
            warnings.Add("بسته‌های محتوای بازی شناسایی شدند؛ امکان ویرایش امن آن‌ها هنوز تأیید نشده است.");

        if (binaries.Length == 0)
            warnings.Add("فایل اجرایی بازی در مسیرهای استاندارد Binaries پیدا نشد.");

        return new GameScanResult(
            root,
            looksLikeUnreal ? GameEngine.UnrealEngine : GameEngine.Unknown,
            projectFile,
            projectName,
            engineVersion,
            hasPak,
            hasIoStore,
            binaries,
            warnings,
            DateTimeOffset.UtcNow);
    }

    private sealed class UProjectMetadata
    {
        [JsonPropertyName("EngineAssociation")]
        public string? EngineAssociation { get; init; }
    }
}
