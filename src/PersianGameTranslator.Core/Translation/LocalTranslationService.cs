using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace PersianGameTranslator.Core.Translation;

public sealed record TranslationProgress(int Completed, int Total, string Key);
public sealed record TranslationRunResult(int Total, int Translated, int Skipped, IReadOnlyList<string> Warnings);

/// <summary>Offline-first translation through a locally running Ollama server. No cloud API key is used.</summary>
public sealed class LocalTranslationService : IDisposable
{
    private readonly HttpClient _http;
    private static readonly Regex ProtectedToken = new(
        @"\{\{.*?\}\}|\{[^{}]+\}|%\d*\$?[sdif]|<[^>]+>|\\[nrt]",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public LocalTranslationService(string endpoint = "http://localhost:11434", TimeSpan? timeout = null)
    {
        _http = new HttpClient { BaseAddress = new Uri(endpoint.TrimEnd('/') + "/"), Timeout = timeout ?? TimeSpan.FromMinutes(3) };
    }

    public async Task<TranslationRunResult> TranslateTsvAsync(
        string inputPath, string outputPath, string model,
        IProgress<TranslationProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(inputPath)) throw new FileNotFoundException("فایل TSV ورودی پیدا نشد.", inputPath);
        if (string.IsNullOrWhiteSpace(model)) throw new ArgumentException("نام مدل محلی الزامی است.", nameof(model));

        var lines = await File.ReadAllLinesAsync(inputPath, Encoding.UTF8, cancellationToken);
        if (lines.Length == 0) throw new InvalidDataException("فایل TSV خالی است.");

        var header = SplitTsv(lines[0]);
        var keyIndex = Array.FindIndex(header, h => h.Equals("key", StringComparison.OrdinalIgnoreCase));
        var sourceIndex = Array.FindIndex(header, h => h.Equals("source_text", StringComparison.OrdinalIgnoreCase));
        if (sourceIndex < 0) sourceIndex = Array.FindIndex(header, h => h.Equals("localized_text", StringComparison.OrdinalIgnoreCase));
        if (sourceIndex < 0) throw new InvalidDataException("ستون source_text یا localized_text پیدا نشد.");

        var translationIndex = Array.FindIndex(header, h => h.Equals("translation_fa", StringComparison.OrdinalIgnoreCase));
        var outputHeader = header.ToList();
        if (translationIndex < 0) { translationIndex = outputHeader.Count; outputHeader.Add("translation_fa"); }

        var rows = new List<string[]> { outputHeader.ToArray() };
        var warnings = new List<string>();
        var translated = 0;
        var skipped = 0;
        var total = lines.Length - 1;

        for (var i = 1; i < lines.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            var cells = SplitTsv(lines[i]).ToList();
            while (cells.Count < outputHeader.Count) cells.Add(string.Empty);
            var source = sourceIndex < cells.Count ? cells[sourceIndex] : string.Empty;
            var key = keyIndex >= 0 && keyIndex < cells.Count ? cells[keyIndex] : $"row-{i}";
            if (string.IsNullOrWhiteSpace(source) || !string.IsNullOrWhiteSpace(cells[translationIndex]))
            {
                skipped++;
            }
            else
            {
                try
                {
                    cells[translationIndex] = await TranslateOneAsync(source, model, cancellationToken);
                    translated++;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    warnings.Add($"{key}: {ex.Message}");
                    skipped++;
                }
            }
            rows.Add(cells.ToArray());
            progress?.Report(new TranslationProgress(i, total, key));
        }

        var output = string.Join(Environment.NewLine, rows.Select(row => string.Join("\t", row.Select(EscapeTsv))));
        var fullOutput = Path.GetFullPath(outputPath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullOutput)!);
        await File.WriteAllTextAsync(fullOutput, output + Environment.NewLine, new UTF8Encoding(false), cancellationToken);
        return new TranslationRunResult(total, translated, skipped, warnings);
    }

    private async Task<string> TranslateOneAsync(string source, string model, CancellationToken ct)
    {
        var tokens = new List<string>();
        var protectedSource = ProtectedToken.Replace(source, match =>
        {
            var token = $"⟦PGT{tokens.Count:D4}⟧";
            tokens.Add(match.Value);
            return token;
        });

        var prompt = "Translate the game UI text below into natural, concise Persian (Farsi). " +
            "Return only the translation. Preserve every ⟦PGT####⟧ token exactly, in the same order. " +
            "Do not translate identifiers, variables, markup, or formatting tokens. Keep the meaning and tone suitable for a video game.\n\n" +
            protectedSource;

        using var response = await _http.PostAsJsonAsync("api/generate", new
        {
            model, prompt, stream = false,
            options = new { temperature = 0.1, num_ctx = 4096 }
        }, ct);
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        if (!document.RootElement.TryGetProperty("response", out var value))
            throw new InvalidDataException("پاسخ مدل محلی فاقد فیلد response است.");
        var result = value.GetString()?.Trim() ?? string.Empty;
        if (result.Length == 0) throw new InvalidDataException("مدل ترجمه خالی برگرداند.");

        for (var i = 0; i < tokens.Count; i++)
        {
            var token = $"⟦PGT{i:D4}⟧";
            if (!result.Contains(token, StringComparison.Ordinal))
                throw new InvalidDataException($"مدل نشانه محافظت‌شده {i + 1} را تغییر داده است؛ ترجمه رد شد.");
            result = result.Replace(token, tokens[i], StringComparison.Ordinal);
        }
        if (Regex.IsMatch(result, @"⟦PGT\d{4}⟧"))
            throw new InvalidDataException("نشانه محافظت‌شده ناشناخته در پاسخ مدل باقی مانده است.");
        return result;
    }

    private static string[] SplitTsv(string line) => line.Split('\t').Select(UnescapeTsv).ToArray();
    private static string UnescapeTsv(string value) => value.Replace("\\t", "\t").Replace("\\r", "\r").Replace("\\n", "\n").Replace("\\\\", "\\");
    private static string EscapeTsv(string value) => value.Replace("\\", "\\\\").Replace("\t", "\\t").Replace("\r", "\\r").Replace("\n", "\\n");

    public void Dispose() => _http.Dispose();
}
