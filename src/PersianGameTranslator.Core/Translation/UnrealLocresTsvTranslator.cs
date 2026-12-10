using System.Text;

namespace PersianGameTranslator.Core.Translation;

public sealed record LocresTsvTranslationResult(int RowsTranslated, string OutputPath);

/// <summary>Translates only the source_text column of an exported LOCRES TSV; it never compiles or writes binary LOCRES.</summary>
public sealed class UnrealLocresTsvTranslator
{
    private const int BatchSize = 30;

    public async Task<LocresTsvTranslationResult> TranslateAsync(
        string inputPath,
        string outputPath,
        OpenAiCompatibleTranslationProvider provider,
        string gameContext,
        CancellationToken cancellationToken = default)
    {
        var lines = await File.ReadAllLinesAsync(inputPath, Encoding.UTF8, cancellationToken);
        if (lines.Length == 0 || !lines[0].Equals("namespace\tkey\tsource_text", StringComparison.Ordinal))
            throw new InvalidDataException("فایل TSV ساختار شناخته‌شده خروجی LOCRES را ندارد.");

        var rows = new List<(int Line, string[] Columns, string Source)>();
        for (var i = 1; i < lines.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            var columns = lines[i].Split('\t');
            if (columns.Length != 3)
                throw new InvalidDataException($"ساختار ردیف {i + 1} معتبر نیست؛ هیچ خروجی‌ای نوشته نشد.");
            rows.Add((i, columns, Unescape(columns[2])));
        }

        var translated = new Dictionary<int, string>();
        for (var offset = 0; offset < rows.Count; offset += BatchSize)
        {
            var batch = rows.Skip(offset).Take(BatchSize).ToArray();
            var results = await provider.TranslateBatchAsync(batch.Select(x => x.Source).ToArray(),
                gameContext, cancellationToken);
            for (var i = 0; i < batch.Length; i++)
                translated[batch[i].Line] = Escape(results[i]);
        }

        var outputLines = lines.ToArray();
        foreach (var row in rows)
            outputLines[row.Line] = row.Columns[0] + "\t" + row.Columns[1] + "\t" + translated[row.Line];

        var fullOutput = Path.GetFullPath(outputPath);
        var fullInput = Path.GetFullPath(inputPath);
        if (fullOutput.Equals(fullInput, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("فایل ترجمه‌شده نباید روی فایل استخراج‌شده نوشته شود.");
        Directory.CreateDirectory(Path.GetDirectoryName(fullOutput)!);
        var temp = fullOutput + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllLinesAsync(temp, outputLines, new UTF8Encoding(false), cancellationToken);
            File.Move(temp, fullOutput, true);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }

        return new(rows.Count, fullOutput);
    }

    private static string Unescape(string value)
    {
        var builder = new StringBuilder(value.Length);
        for (var i = 0; i < value.Length; i++)
        {
            if (value[i] == '\\\\' && i + 1 < value.Length)
            {
                var next = value[++i];
                builder.Append(next switch { 't' => '\\t', 'r' => '\\r', 'n' => '\\n', '\\\\' => '\\\\', _ => next });
            }
            else builder.Append(value[i]);
        }
        return builder.ToString();
    }

    private static string Escape(string value) => value
        .Replace("\\", "\\\\").Replace("\t", "\\t")
        .Replace("\r", "\\r").Replace("\n", "\\n");
}
