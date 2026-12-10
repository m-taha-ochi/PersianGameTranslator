using System.Text;

namespace PersianGameTranslator.Core.Games;

/// <summary>
/// Rewrites Unreal LOCRES v0-v3 while preserving namespace/key hashes and source-string hashes.
/// Only localized string values are replaced. It requires the exact original binary as input.
/// </summary>
public sealed class UnrealLocresBinaryRewriter
{
    private static readonly byte[] Magic =
    {
        0x0E, 0x14, 0x74, 0x75, 0x67, 0x4A, 0x03, 0xFC,
        0x4A, 0x15, 0x90, 0x9D, 0xC3, 0x37, 0x7F, 0x1B
    };
    private const int MaxEntries = 2_000_000;
    private const int MaxStringBytes = 16 * 1024 * 1024;

    private sealed record FStringValue(string Value, byte[] OriginalEncoding)
    {
        public static FStringValue Read(BinaryReader reader)
        {
            var length = reader.ReadInt32();
            if (length == 0) return new("", BitConverter.GetBytes(0));
            if (length == int.MinValue || Math.Abs((long)length) > MaxStringBytes / 2)
                throw new InvalidDataException("Invalid Unreal FString length.");
            if (length > 0)
            {
                var bytes = reader.ReadBytes(length);
                if (bytes.Length != length || bytes[^1] != 0)
                    throw new InvalidDataException("Truncated ANSI FString.");
                var raw = BitConverter.GetBytes(length).Concat(bytes).ToArray();
                return new(Encoding.Latin1.GetString(bytes, 0, bytes.Length - 1), raw);
            }
            else
            {
                var byteCount = checked(-length * 2);
                var bytes = reader.ReadBytes(byteCount);
                if (bytes.Length != byteCount || bytes[^1] != 0 || bytes[^2] != 0)
                    throw new InvalidDataException("Truncated UTF-16 FString.");
                var raw = BitConverter.GetBytes(length).Concat(bytes).ToArray();
                return new(Encoding.Unicode.GetString(bytes, 0, bytes.Length - 2), raw);
            }
        }

        public void Write(BinaryWriter writer, string? replacement = null)
        {
            if (OriginalEncoding.Length > 0 &&
                (replacement is null || replacement.Equals(Value, StringComparison.Ordinal)))
            {
                writer.Write(OriginalEncoding);
                return;
            }

            // Unreal uses a negative character count for UTF-16 strings.
            var bytes = Encoding.Unicode.GetBytes((replacement ?? Value) + "\0");
            writer.Write(-(bytes.Length / 2));
            writer.Write(bytes);
        }
    }

    private sealed class Entry
    {
        public uint KeyHash;
        public FStringValue Key = new("", Array.Empty<byte>());
        public uint SourceStringHash;
        public FStringValue Localized = new("", Array.Empty<byte>());
    }

    private sealed class Namespace
    {
        public uint NameHash;
        public FStringValue Name = new("", Array.Empty<byte>());
        public List<Entry> Entries { get; } = new();
    }

    private sealed class Document
    {
        public byte Version;
        public List<Namespace> Namespaces { get; } = new();
    }

    public async Task<int> RewriteFromTsvAsync(
        string originalLocresPath,
        string translatedTsvPath,
        string outputLocresPath,
        CancellationToken cancellationToken = default)
    {
        var original = await File.ReadAllBytesAsync(originalLocresPath, cancellationToken);
        var document = Parse(original);
        var translations = ReadTsv(await File.ReadAllLinesAsync(translatedTsvPath, Encoding.UTF8, cancellationToken));
        var applied = 0;
        var matched = 0;
        foreach (var ns in document.Namespaces)
        {
            foreach (var entry in ns.Entries)
            {
                if (translations.TryGetValue((ns.Name.Value, entry.Key.Value), out var translated))
                {
                    matched++;
                    if (string.IsNullOrWhiteSpace(translated))
                        throw new InvalidDataException("Empty translation encountered; binary output was not written.");
                    if (!entry.Localized.Value.Equals(translated, StringComparison.Ordinal))
                    {
                        entry.Localized = new FStringValue(translated, Array.Empty<byte>());
                        applied++;
                    }
                }
            }
        }

        if (matched != translations.Count)
            throw new InvalidDataException($"{translations.Count - matched} TSV row(s) did not match the original LOCRES keys; no binary output was written.");
        if (applied == 0)
            throw new InvalidDataException("No LOCRES entries changed; no binary output was written.");

        var output = Serialize(document);
        // Read-after-write verification: same version, namespaces, keys and source hashes.
        var verified = Parse(output);
        ValidateRoundTrip(document, verified);
        var fullOutput = Path.GetFullPath(outputLocresPath);
        var fullOriginal = Path.GetFullPath(originalLocresPath);
        if (fullOutput.Equals(fullOriginal, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The original LOCRES file cannot be overwritten.");
        Directory.CreateDirectory(Path.GetDirectoryName(fullOutput)!);
        var temp = fullOutput + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllBytesAsync(temp, output, cancellationToken);
            File.Move(temp, fullOutput, true);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
        return applied;
    }

    private static Dictionary<(string Namespace, string Key), string> ReadTsv(string[] lines)
    {
        if (lines.Length == 0 || lines[0] != "namespace\tkey\tsource_text")
            throw new InvalidDataException("Translated TSV header is invalid.");
        var result = new Dictionary<(string, string), string>();
        for (var i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            var columns = lines[i].Split('\t');
            if (columns.Length != 3) throw new InvalidDataException($"Invalid TSV row {i + 1}.");
            var ns = Unescape(columns[0]);
            var key = Unescape(columns[1]);
            var value = Unescape(columns[2]);
            if (!result.TryAdd((ns, key), value))
                throw new InvalidDataException($"Duplicate namespace/key at TSV row {i + 1}.");
        }
        return result;
    }

    private static string Unescape(string value)
    {
        var b = new StringBuilder(value.Length);
        for (var i = 0; i < value.Length; i++)
        {
            if (value[i] == '\\\\' && i + 1 < value.Length)
            {
                var next = value[++i];
                b.Append(next switch { 't' => '\t', 'r' => '\r', 'n' => '\n', '\\\\' => '\\\\', _ => next });
            }
            else b.Append(value[i]);
        }
        return b.ToString();
    }

    private static Document Parse(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes, writable: false);
        using var reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
        var doc = new Document();
        var header = reader.ReadBytes(16);
        if (header.Length == 16 && header.AsSpan().SequenceEqual(Magic))
            doc.Version = reader.ReadByte();
        else
        {
            doc.Version = 0;
            stream.Position = 0;
        }
        if (doc.Version > 3) throw new NotSupportedException($"LOCRES version {doc.Version} is not supported.");
        var lutOffset = -1L;
        if (doc.Version >= 1)
        {
            lutOffset = reader.ReadInt64();
            if (lutOffset < -1 || lutOffset > bytes.LongLength - 4)
                throw new InvalidDataException("Invalid LOCRES string-table offset.");
        }
        if (doc.Version >= 2) _ = reader.ReadUInt32(); // EntriesCount, recalculated on write.

        var namespaceCount = reader.ReadUInt32();
        if (namespaceCount > MaxEntries) throw new InvalidDataException("LOCRES namespace count exceeds safety limit.");
        var entryCount = 0;
        for (var i = 0; i < namespaceCount; i++)
        {
            var ns = new Namespace();
            if (doc.Version >= 2) ns.NameHash = reader.ReadUInt32();
            ns.Name = FStringValue.Read(reader);
            var keyCount = reader.ReadUInt32();
            entryCount = checked(entryCount + (int)keyCount);
            if (entryCount > MaxEntries) throw new InvalidDataException("LOCRES entry count exceeds safety limit.");
            for (var j = 0; j < keyCount; j++)
            {
                var entry = new Entry();
                if (doc.Version >= 2) entry.KeyHash = reader.ReadUInt32();
                entry.Key = FStringValue.Read(reader);
                entry.SourceStringHash = reader.ReadUInt32();
                if (doc.Version >= 1)
                {
                    var index = reader.ReadInt32();
                    entry.Localized = new FStringValue($"\0LUT:{index}", Array.Empty<byte>());
                }
                else entry.Localized = FStringValue.Read(reader);
                ns.Entries.Add(entry);
            }
            doc.Namespaces.Add(ns);
        }

        if (doc.Version >= 1)
        {
            var localizedStrings = new List<FStringValue>();
            if (lutOffset != -1)
            {
                var returnPosition = stream.Position;
                stream.Position = lutOffset;
                var count = reader.ReadUInt32();
                if (count > MaxEntries) throw new InvalidDataException("LOCRES string table exceeds safety limit.");
                for (var i = 0; i < count; i++)
                {
                    var value = FStringValue.Read(reader);
                    localizedStrings.Add(value);
                    if (doc.Version >= 2) _ = reader.ReadInt32(); // Reference count is recalculated.
                }
                stream.Position = returnPosition;
            }
            foreach (var ns in doc.Namespaces)
                foreach (var entry in ns.Entries)
                {
                    var marker = entry.Localized.Value;
                    if (!marker.StartsWith("\0LUT:", StringComparison.Ordinal)) continue;
                    if (!int.TryParse(marker.AsSpan(5), out var index) || index < 0 || index >= localizedStrings.Count)
                        throw new InvalidDataException("LOCRES contains an invalid localized-string index.");
                    entry.Localized = localizedStrings[index];
                }
        }
        return doc;
    }

    private static byte[] Serialize(Document doc)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        if (doc.Version >= 1)
        {
            writer.Write(Magic);
            writer.Write(doc.Version);
        }
        var lutOffsetPosition = -1L;
        if (doc.Version >= 1)
        {
            lutOffsetPosition = stream.Position;
            writer.Write(-1L);
        }
        if (doc.Version >= 2) writer.Write((uint)doc.Namespaces.Sum(n => n.Entries.Count));
        writer.Write((uint)doc.Namespaces.Count);

        var lut = new List<FStringValue>();
        var lutIndexes = new Dictionary<string, int>(StringComparer.Ordinal);
        var references = new List<int>();
        if (doc.Version >= 1)
        {
            foreach (var ns in doc.Namespaces)
                foreach (var entry in ns.Entries)
                {
                    if (!lutIndexes.TryGetValue(entry.Localized.Value, out var index))
                    {
                        index = lut.Count;
                        lutIndexes.Add(entry.Localized.Value, index);
                        lut.Add(entry.Localized);
                        references.Add(0);
                    }
                    references[index]++;
                }
        }

        foreach (var ns in doc.Namespaces)
        {
            if (doc.Version >= 2) writer.Write(ns.NameHash);
            ns.Name.Write(writer);
            writer.Write((uint)ns.Entries.Count);
            foreach (var entry in ns.Entries)
            {
                if (doc.Version >= 2) writer.Write(entry.KeyHash);
                entry.Key.Write(writer);
                writer.Write(entry.SourceStringHash);
                if (doc.Version >= 1) writer.Write(lutIndexes[entry.Localized.Value]);
                else entry.Localized.Write(writer);
            }
        }

        if (doc.Version >= 1)
        {
            var lutOffset = stream.Position;
            writer.Write((uint)lut.Count);
            for (var i = 0; i < lut.Count; i++)
            {
                lut[i].Write(writer);
                if (doc.Version >= 2) writer.Write(references[i]);
            }
            var end = stream.Position;
            stream.Position = lutOffsetPosition;
            writer.Write(lutOffset);
            stream.Position = end;
        }
        writer.Flush();
        return stream.ToArray();
    }

    private static void ValidateRoundTrip(Document expected, Document actual)
    {
        if (expected.Version != actual.Version || expected.Namespaces.Count != actual.Namespaces.Count)
            throw new InvalidDataException("LOCRES round-trip verification failed.");
        for (var i = 0; i < expected.Namespaces.Count; i++)
        {
            var a = expected.Namespaces[i];
            var b = actual.Namespaces[i];
            if (a.Name.Value != b.Name.Value || a.NameHash != b.NameHash || a.Entries.Count != b.Entries.Count)
                throw new InvalidDataException("LOCRES namespace verification failed.");
            for (var j = 0; j < a.Entries.Count; j++)
            {
                var x = a.Entries[j];
                var y = b.Entries[j];
                if (x.Key.Value != y.Key.Value || x.KeyHash != y.KeyHash ||
                    x.SourceStringHash != y.SourceStringHash || x.Localized.Value != y.Localized.Value)
                    throw new InvalidDataException("LOCRES entry verification failed.");
            }
        }
    }
}
