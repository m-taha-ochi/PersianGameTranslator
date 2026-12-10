using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace PersianGameTranslator.Core.Translation;

public sealed record TranslationMemoryEntry(string Source, string Persian, string Context, DateTimeOffset UpdatedAt);
public sealed record GlossaryEntry(string Source, string Persian, string Notes);

/// <summary>Small dependency-free JSON stores for approved translations and game terminology.</summary>
public sealed class LocalizationMemory
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _root;

    public LocalizationMemory(string? rootDirectory = null)
    {
        _root = Path.GetFullPath(rootDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PersianGameTranslator", "Localization"));
    }

    public async Task<IReadOnlyList<TranslationMemoryEntry>> ReadMemoryAsync(CancellationToken ct = default)
    {
        var path = Path.Combine(_root, "translation-memory.json");
        if (!File.Exists(path)) return Array.Empty<TranslationMemoryEntry>();
        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<List<TranslationMemoryEntry>>(stream, JsonOptions, ct)
            ?? new List<TranslationMemoryEntry>();
    }

    public async Task SaveApprovedTranslationAsync(string source, string persian, string context = "",
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(source) || string.IsNullOrWhiteSpace(persian))
            throw new ArgumentException("متن مبدأ و ترجمه تأییدشده نباید خالی باشند.");
        Directory.CreateDirectory(_root);
        var entries = (await ReadMemoryAsync(ct)).ToDictionary(
            x => MakeKey(x.Source, x.Context), StringComparer.Ordinal);
        var entry = new TranslationMemoryEntry(source, persian, context, DateTimeOffset.UtcNow);
        entries[MakeKey(source, context)] = entry;
        await WriteAtomicAsync(Path.Combine(_root, "translation-memory.json"), entries.Values
            .OrderBy(x => x.Source, StringComparer.Ordinal).ToList(), ct);
    }

    public async Task<IReadOnlyList<GlossaryEntry>> ReadGlossaryAsync(CancellationToken ct = default)
    {
        var path = Path.Combine(_root, "glossary.json");
        if (!File.Exists(path)) return Array.Empty<GlossaryEntry>();
        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<List<GlossaryEntry>>(stream, JsonOptions, ct)
            ?? new List<GlossaryEntry>();
    }

    public async Task SaveGlossaryTermAsync(GlossaryEntry term, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(term.Source) || string.IsNullOrWhiteSpace(term.Persian))
            throw new ArgumentException("اصطلاح مبدأ و معادل فارسی الزامی است.");
        Directory.CreateDirectory(_root);
        var entries = (await ReadGlossaryAsync(ct)).ToDictionary(x => x.Source, StringComparer.OrdinalIgnoreCase);
        entries[term.Source] = term;
        await WriteAtomicAsync(Path.Combine(_root, "glossary.json"), entries.Values
            .OrderBy(x => x.Source, StringComparer.OrdinalIgnoreCase).ToList(), ct);
    }

    public async Task<string?> FindApprovedTranslationAsync(string source, string context = "",
        CancellationToken ct = default)
    {
        var entries = await ReadMemoryAsync(ct);
        var key = MakeKey(source, context);
        return entries.FirstOrDefault(x => MakeKey(x.Source, x.Context) == key)?.Persian;
    }

    private static string MakeKey(string source, string context)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(context.Trim() + "\0" + source.Trim()));
        return Convert.ToHexString(bytes);
    }

    private static async Task WriteAtomicAsync<T>(string path, T value, CancellationToken ct)
    {
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                81920, FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                await JsonSerializer.SerializeAsync(stream, value, JsonOptions, ct);
                await stream.FlushAsync(ct);
            }
            File.Move(temp, path, true);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }
}
