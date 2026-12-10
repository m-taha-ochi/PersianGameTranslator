using System.Text;
using System.Text.Json;

namespace PersianGameTranslator.Core.Games;

/// <summary>
/// Read-only executable-led game inspection. It never extracts archives or changes game files.
/// </summary>
public sealed class GameScanner
{
    private static readonly HashSet<string> TextExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".json", ".ini", ".cfg", ".xml", ".csv", ".tsv", ".txt", ".po", ".pot",
        ".yaml", ".yml", ".toml", ".strings", ".rpy", ".html", ".htm"
    };

    private static readonly HashSet<string> IgnoredDirectories = new(StringComparer.OrdinalIgnoreCase)
    {
        ".git", "cache", "caches", "crashdumps", "logs", "temp", "tmp",
        "shadercache", "saved", "screenshots", "redistributables"
    };

    private const int MaxFilesToInspect = 15000;
    private const long MaxTextFileBytes = 5 * 1024 * 1024;
    private const int MaxCandidates = 3000;

    public async Task<GameScanResult> ScanExecutableAsync(
        string executablePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(executablePath))
            throw new ArgumentException("مسیر فایل اجرایی مشخص نشده است.", nameof(executablePath));

        var exe = Path.GetFullPath(executablePath);
        if (!File.Exists(exe) || !string.Equals(Path.GetExtension(exe), ".exe", StringComparison.OrdinalIgnoreCase))
            throw new FileNotFoundException("یک فایل اجرایی معتبر با پسوند .exe انتخاب کنید.", exe);

        var root = FindInstallRoot(Path.GetDirectoryName(exe)!);
        var allFiles = EnumerateFilesSafely(root, cancellationToken).ToArray();
        var engine = DetectEngine(root, exe, allFiles, out var evidence);
        var candidates = new List<TextFileCandidate>();
        var warnings = new List<string>();
        var pakFiles = allFiles.Where(f => Path.GetExtension(f).Equals(".pak", StringComparison.OrdinalIgnoreCase)).Take(100).ToArray();
        var pakInspector = new PakArchiveInspector();
        var pakReports = new List<PakArchiveInfo>();
        foreach (var pak in pakFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try { pakReports.Add(await pakInspector.InspectAsync(pak, cancellationToken)); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                pakReports.Add(new PakArchiveInfo(pak, new FileInfo(pak).Length, PakIndexStatus.Invalid, null, null, "خواندن فایل ممکن نشد: " + ex.Message));
            }
        }

        foreach (var file in allFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!TextExtensions.Contains(Path.GetExtension(file)) ||
                candidates.Count >= MaxCandidates)
                continue;

            var info = new FileInfo(file);
            if (info.Length == 0 || info.Length > MaxTextFileBytes)
                continue;

            var relative = Path.GetRelativePath(root, file);
            if (!LooksRelevant(relative) && !await LooksLikeTextResourceAsync(file, cancellationToken))
                continue;

            var textCheck = await InspectTextAsync(file, cancellationToken);
            if (!textCheck.IsReadableText)
                continue;

            candidates.Add(new TextFileCandidate(
                relative, info.Length, textCheck.EncodingName,
                textCheck.LooksLikeLocalization, textCheck.Sample));
        }

        if (allFiles.Length >= MaxFilesToInspect)
            warnings.Add($"برای جلوگیری از اسکن طولانی، بررسی پس از {MaxFilesToInspect:N0} فایل متوقف شد.");
        if (candidates.Count >= MaxCandidates)
            warnings.Add($"فهرست فایل‌های متنی به سقف امن {MaxCandidates:N0} مورد رسید.");
        if (candidates.Count == 0)
            warnings.Add("فایل متنیِ قابل‌خواندن و مناسبِ ترجمه پیدا نشد؛ ممکن است متن‌ها داخل بسته‌های باینری باشند.");
        if (engine == GameEngine.Unknown)
            warnings.Add("موتور بازی با اطمینان کافی شناسایی نشد؛ نتیجه را دستی بررسی کنید.");
        if (allFiles.Any(f => Path.GetExtension(f).Equals(".pak", StringComparison.OrdinalIgnoreCase) ||
                              Path.GetExtension(f).Equals(".ucas", StringComparison.OrdinalIgnoreCase) ||
                              Path.GetExtension(f).Equals(".utoc", StringComparison.OrdinalIgnoreCase)))
            warnings.Add("آرشیوهای بسته‌بندی‌شده پیدا شدند؛ در این مرحله فقط شناسایی شده‌اند و باز یا تغییر داده نمی‌شوند.");

        await Task.Yield();
        return new GameScanResult(
            root, exe, engine, GetConfidence(engine, evidence.Count), evidence,
            candidates.OrderByDescending(c => c.LooksLikeLocalization).ThenBy(c => c.RelativePath).ToArray(),
            allFiles.Length, warnings, DateTimeOffset.UtcNow, pakReports);
    }

    private static string FindInstallRoot(string executableDirectory)
    {
        var current = new DirectoryInfo(executableDirectory);
        for (var i = 0; current is not null && i < 4; i++, current = current.Parent)
        {
            var name = current.Name;
            if (name.Equals("Win64", StringComparison.OrdinalIgnoreCase) ||
                name.Equals("Win32", StringComparison.OrdinalIgnoreCase))
                return current.Parent?.Parent?.FullName ?? current.FullName;

            if (Directory.Exists(Path.Combine(current.FullName, "Content")) ||
                Directory.Exists(Path.Combine(current.FullName, "Engine")) ||
                Directory.Exists(Path.Combine(current.FullName, "Data")) ||
                Directory.Exists(Path.Combine(current.FullName, "www")))
                return current.FullName;
        }
        return executableDirectory;
    }

    private static IEnumerable<string> EnumerateFilesSafely(string root, CancellationToken token)
    {
        var pending = new Stack<string>();
        pending.Push(root);
        var count = 0;
        while (pending.Count > 0 && count < MaxFilesToInspect)
        {
            token.ThrowIfCancellationRequested();
            var directory = pending.Pop();
            IEnumerable<string> dirs;
            IEnumerable<string> files;
            try
            {
                dirs = Directory.EnumerateDirectories(directory).ToArray();
                files = Directory.EnumerateFiles(directory).ToArray();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                continue;
            }

            foreach (var subdirectory in dirs)
                if (!IgnoredDirectories.Contains(Path.GetFileName(subdirectory)))
                    pending.Push(subdirectory);

            foreach (var file in files)
            {
                yield return file;
                if (++count >= MaxFilesToInspect) yield break;
            }
        }
    }

    private static GameEngine DetectEngine(string root, string exe, IReadOnlyList<string> files, out List<string> evidence)
    {
        evidence = new List<string>();
        var paths = files.Select(f => "/" + Path.GetRelativePath(root, f).Replace('\\', '/').TrimStart('/')).ToArray();
        var exeName = Path.GetFileNameWithoutExtension(exe);

        bool Has(string fragment) => paths.Any(p => p.Contains(fragment, StringComparison.OrdinalIgnoreCase));
        bool HasFile(string name) => paths.Any(p => Path.GetFileName(p).Equals(name, StringComparison.OrdinalIgnoreCase));

        if (Has("/globalgamemanagers") || Has("/unityplayer.dll") || Has("/il2cpp_data/"))
        {
            if (Has("/globalgamemanagers")) evidence.Add("Unity: *_Data/globalgamemanagers");
            if (Has("/unityplayer.dll")) evidence.Add("Unity: UnityPlayer.dll");
            if (Has("/il2cpp_data/")) evidence.Add("Unity: il2cpp_data");
            return GameEngine.Unity;
        }
        if (Has("/content/paks/") || Has("/engine/binaries/") || HasFile(exeName + ".uproject"))
        {
            if (Has("/content/paks/")) evidence.Add("Unreal: Content/Paks");
            if (Has("/engine/binaries/")) evidence.Add("Unreal: Engine/Binaries");
            return GameEngine.UnrealEngine;
        }
        if (Has("/.godot/") || HasFile("project.godot") || Has("/godot.windows."))
        {
            evidence.Add("Godot project/runtime signature");
            return GameEngine.Godot;
        }
        if (Has("/www/data/") || HasFile("rpg_core.js") || HasFile("rmmz_core.js"))
        {
            evidence.Add("RPG Maker: www/data or core runtime");
            return GameEngine.RpgMaker;
        }
        if (HasFile("data.win") || Has("/data.win"))
        {
            evidence.Add("GameMaker: data.win");
            return GameEngine.GameMaker;
        }
        if (HasFile("renpy.exe") || Has("/renpy/") || HasFile("script.rpa"))
        {
            evidence.Add("Ren'Py runtime/archive signature");
            return GameEngine.RenPy;
        }
        if (HasFile("gameassembly.dll"))
        {
            evidence.Add("Unity IL2CPP runtime signature");
            return GameEngine.Unity;
        }
        return GameEngine.Unknown;
    }

    private static DetectionConfidence GetConfidence(GameEngine engine, int evidenceCount) =>
        engine == GameEngine.Unknown ? DetectionConfidence.Low :
        evidenceCount >= 2 ? DetectionConfidence.High : DetectionConfidence.Medium;

    private static bool LooksRelevant(string relativePath)
    {
        var p = relativePath.Replace('\\', '/');
        return p.Contains("localization", StringComparison.OrdinalIgnoreCase) ||
               p.Contains("localisation", StringComparison.OrdinalIgnoreCase) ||
               p.Contains("/locale", StringComparison.OrdinalIgnoreCase) ||
               p.Contains("/language", StringComparison.OrdinalIgnoreCase) ||
               p.Contains("/dialog", StringComparison.OrdinalIgnoreCase) ||
               p.Contains("/text", StringComparison.OrdinalIgnoreCase) ||
               p.Contains("/string", StringComparison.OrdinalIgnoreCase) ||
               p.Contains("/translation", StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<bool> LooksLikeTextResourceAsync(string path, CancellationToken token)
    {
        try
        {
            var bytes = new byte[Math.Min(4096, (int)new FileInfo(path).Length)];
            await using var stream = File.OpenRead(path);
            var read = await stream.ReadAsync(bytes, token);
            if (read == 0) return false;
            var printable = bytes.Take(read).Count(b => b == 9 || b == 10 || b == 13 || b >= 32);
            return printable >= read * 0.88;
        }
        catch { return false; }
    }

    private static async Task<(bool IsReadableText, string EncodingName, bool LooksLikeLocalization, string Sample)>
        InspectTextAsync(string path, CancellationToken token)
    {
        try
        {
            var bytes = await File.ReadAllBytesAsync(path, token);
            Encoding encoding = new UTF8Encoding(false, true);
            var offset = 0;
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE) { encoding = Encoding.Unicode; offset = 2; }
            else if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF) { encoding = Encoding.BigEndianUnicode; offset = 2; }
            var content = encoding.GetString(bytes, offset, bytes.Length - offset);
            var visible = content.Take(Math.Min(content.Length, 2000)).Count(c => !char.IsControl(c) || c is '\r' or '\n' or '\t');
            if (content.Length == 0 || visible < Math.Min(content.Length, 2000) * 0.9)
                return (false, "", false, "");
            var localization = content.Contains("dialog", StringComparison.OrdinalIgnoreCase) ||
                               content.Contains("text", StringComparison.OrdinalIgnoreCase) ||
                               content.Contains("translation", StringComparison.OrdinalIgnoreCase) ||
                               content.Contains("subtitle", StringComparison.OrdinalIgnoreCase) ||
                               content.Contains("language", StringComparison.OrdinalIgnoreCase);
            var sample = content.Replace('\r', ' ').Replace('\n', ' ').Trim();
            if (sample.Length > 120) sample = sample[..120] + "…";
            return (true, encoding.WebName, localization, sample);
        }
        catch (DecoderFallbackException) { return (false, "", false, ""); }
        catch (IOException) { return (false, "", false, ""); }
        catch (UnauthorizedAccessException) { return (false, "", false, ""); }
    }
}
