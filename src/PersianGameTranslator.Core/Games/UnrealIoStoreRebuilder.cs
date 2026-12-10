using System.Diagnostics;
using System.Text.Json;\nusing System.Security.Cryptography;

namespace PersianGameTranslator.Core.Games;

public sealed record UnrealIoStoreBuildResult(string OutputUtoc, string OutputUcas, int ChunksReplaced);

/// <summary>
/// Rebuilds a complete IoStore container from its raw chunk manifest, replacing only chunks
/// whose virtual paths match staged files. This is not a patch-container writer.
/// </summary>
public sealed class UnrealIoStoreRebuilder
{
    public async Task<UnrealIoStoreBuildResult> RebuildAsync(
        string retocExecutable, string sourceUtoc, string patchFilesDirectory, string outputUtoc,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(retocExecutable)) throw new FileNotFoundException("retoc.exe was not found.", retocExecutable);
        if (!File.Exists(sourceUtoc)) throw new FileNotFoundException("Source UTOC was not found.", sourceUtoc);
        if (!File.Exists(Path.ChangeExtension(sourceUtoc, ".ucas")))
            throw new FileNotFoundException("The matching source UCAS file was not found.");
        if (!Directory.Exists(patchFilesDirectory)) throw new DirectoryNotFoundException("Patch staging folder was not found.");
        var staged = Directory.GetFiles(patchFilesDirectory, "*", SearchOption.AllDirectories);
        if (staged.Length == 0) throw new InvalidOperationException("There are no staged files to insert.");

        var sourceListing = await RunAsync(retocExecutable,
            new[] { "list", "--all", "--path", Path.GetFullPath(sourceUtoc) }, cancellationToken, useGameKey: true);
        var sourcePaths = sourceListing.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(ExtractListedPath).Where(path => path.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var stagedPaths = staged.Select(file =>
            NormalizeVirtualPath(Path.GetRelativePath(patchFilesDirectory, file))).ToArray();
        var canonicalPaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var stagedPath in stagedPaths)
        {
            var matches = sourcePaths.Where(sourcePath =>
                sourcePath.Equals(stagedPath, StringComparison.OrdinalIgnoreCase) ||
                sourcePath.EndsWith("/" + stagedPath, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (matches.Length != 1)
                throw new InvalidDataException(matches.Length == 0
                    ? "The selected IoStore container does not contain staged path: " + stagedPath
                    : "The staged IoStore path is ambiguous in this container: " + stagedPath);
            canonicalPaths[stagedPath] = matches[0];
        }

        var output = Path.GetFullPath(outputUtoc);
        if (!output.EndsWith(".utoc", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Output must use the .utoc extension.", nameof(outputUtoc));
        var outputUcas = Path.ChangeExtension(output, ".ucas");
        if (File.Exists(output) || File.Exists(outputUcas))
            throw new IOException("IoStore output already exists; choose a new output name.");
        var temp = Path.Combine(Path.GetTempPath(), "PGT-IoStore-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        try
        {
            await RunAsync(retocExecutable, new[] { "unpack-raw", Path.GetFullPath(sourceUtoc), temp }, cancellationToken, useGameKey: true);
            var manifestPath = Path.Combine(temp, "manifest.json");
            var chunksRoot = Path.Combine(temp, "chunks");
            if (!File.Exists(manifestPath) || !Directory.Exists(chunksRoot))
                throw new InvalidDataException("retoc did not produce the expected raw chunk manifest.");
            using var manifest = JsonDocument.Parse(await File.ReadAllTextAsync(manifestPath, cancellationToken));
            if (!manifest.RootElement.TryGetProperty("chunk_paths", out var paths) || paths.ValueKind != JsonValueKind.Object)
                throw new InvalidDataException("retoc raw manifest has no chunk_paths map.");
            var pathMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in paths.EnumerateObject())
            {
                var id = item.Name;
                if (id.Length != 24 || !id.All(Uri.IsHexDigit))
                    throw new NotSupportedException("retoc emitted a chunk ID format this build has not validated; refusing to repack.");
                var chunkPath = Path.Combine(chunksRoot, id);
                if (!File.Exists(chunkPath))
                    throw new InvalidDataException("Raw chunk file is missing for manifest ID " + id);
                pathMap[id] = NormalizeVirtualPath(item.Value.GetString() ?? string.Empty);
            }

            var replaced = 0;
            foreach (var file in staged)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var relative = NormalizeVirtualPath(Path.GetRelativePath(patchFilesDirectory, file));
                var canonicalPath = canonicalPaths[relative];
                var matches = pathMap.Where(x => x.Value.Equals(canonicalPath, StringComparison.OrdinalIgnoreCase)).ToArray();
                if (matches.Length != 1)
                    throw new InvalidDataException(matches.Length == 0
                        ? "No raw IoStore chunk maps to staged resource: " + relative
                        : "More than one IoStore chunk maps to staged resource: " + relative);
                var bytes = await File.ReadAllBytesAsync(file, cancellationToken);
                await File.WriteAllBytesAsync(Path.Combine(chunksRoot, matches[0].Key), bytes, cancellationToken);
                replaced++;
            }

            await RunAsync(retocExecutable, new[] { "pack-raw", temp, output }, cancellationToken);
            if (!File.Exists(output) || !File.Exists(outputUcas) ||
                new FileInfo(output).Length < 64 || new FileInfo(outputUcas).Length == 0)
                throw new InvalidDataException("retoc did not produce both non-empty IoStore output files.");
            await RunAsync(retocExecutable, new[] { "verify", output }, cancellationToken);

            // Round-trip the rebuilt container and compare every replaced chunk byte-for-byte.
            // A successful CLI exit alone is not sufficient evidence that the payload survived packing.
            var verificationRoot = Path.Combine(Path.GetTempPath(), "PGT-IoStore-verify-" + Guid.NewGuid().ToString("N"));
            try
            {
                await RunAsync(retocExecutable,
                    new[] { "unpack-raw", output, verificationRoot }, cancellationToken, useGameKey: true);
                var verifyManifestPath = Path.Combine(verificationRoot, "manifest.json");
                var verifyChunksRoot = Path.Combine(verificationRoot, "chunks");
                if (!File.Exists(verifyManifestPath) || !Directory.Exists(verifyChunksRoot))
                    throw new InvalidDataException("Rebuilt IoStore could not be unpacked for round-trip verification.");
                using var verifyManifest = JsonDocument.Parse(
                    await File.ReadAllTextAsync(verifyManifestPath, cancellationToken));
                if (!verifyManifest.RootElement.TryGetProperty("chunk_paths", out var verifyPaths) ||
                    verifyPaths.ValueKind != JsonValueKind.Object)
                    throw new InvalidDataException("Rebuilt IoStore verification manifest is invalid.");

                var verifiedPaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var item in verifyPaths.EnumerateObject())
                {
                    var id = item.Name;
                    if (id.Length != 24 || !id.All(Uri.IsHexDigit))
                        throw new NotSupportedException("Rebuilt IoStore contains an unvalidated chunk ID format.");
                    verifiedPaths[id] = NormalizeVirtualPath(item.Value.GetString() ?? string.Empty);
                }

                foreach (var file in staged)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var relative = NormalizeVirtualPath(Path.GetRelativePath(patchFilesDirectory, file));
                    var canonicalPath = canonicalPaths[relative];
                    var ids = verifiedPaths.Where(x =>
                        x.Value.Equals(canonicalPath, StringComparison.OrdinalIgnoreCase)).Select(x => x.Key).ToArray();
                    if (ids.Length != 1)
                        throw new InvalidDataException("Rebuilt IoStore lost or duplicated staged path: " + relative);
                    var rebuiltChunk = Path.Combine(verifyChunksRoot, ids[0]);
                    if (!File.Exists(rebuiltChunk))
                        throw new InvalidDataException("Rebuilt IoStore is missing staged chunk: " + relative);
                    await using var expectedStream = new FileStream(
                        file, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024, true);
                    var expectedHash = await SHA256.HashDataAsync(expectedStream, cancellationToken);
                    await using var rebuiltStream = new FileStream(
                        rebuiltChunk, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024, true);
                    var actualHash = await SHA256.HashDataAsync(rebuiltStream, cancellationToken);
                    if (!System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(expectedHash, actualHash))
                        throw new InvalidDataException("Rebuilt IoStore chunk failed SHA-256 round-trip verification: " + relative);
                }
            }
            finally
            {
                if (Directory.Exists(verificationRoot)) Directory.Delete(verificationRoot, true);
            }

            return new(output, outputUcas, replaced);
        }
        catch
        {
            if (File.Exists(output)) File.Delete(output);
            if (File.Exists(outputUcas)) File.Delete(outputUcas);
            throw;
        }
        finally
        {
            if (Directory.Exists(temp)) Directory.Delete(temp, true);
        }
    }

    private static string ExtractListedPath(string line)
    {
        var match = System.Text.RegularExpressions.Regex.Match(line, "[0-9A-Fa-f]{24}");
        if (!match.Success) return string.Empty;
        var afterId = line[(match.Index + match.Length)..].TrimStart();
        var typeEnd = afterId.IndexOf(' ');
        if (typeEnd < 0) return string.Empty;
        var path = afterId[(typeEnd + 1)..].Trim();
        if (path.Length == 0 || path == "-") return string.Empty;
        return NormalizeVirtualPath(path);
    }

    private static string NormalizeVirtualPath(string path)
    {
        var normalized = path.Replace('\\', '/').TrimStart('/');
        if (normalized.StartsWith("../../../", StringComparison.Ordinal)) normalized = normalized[9..];
        var segments = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0 || segments.Any(part => part is "." or ".." || part.Contains(':')))
            throw new InvalidDataException("Unsafe virtual path in IoStore manifest or patch staging folder: " + path);
        return string.Join('/', segments);
    }

    private static async Task<string> RunAsync(string executable, IEnumerable<string> arguments, CancellationToken token, bool useGameKey = false)
    {
        var start = new ProcessStartInfo(executable)
        { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
        if (useGameKey && !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("PGT_UNREAL_AES_KEY")))
        {
            start.ArgumentList.Add("--aes-key");
            start.ArgumentList.Add(Environment.GetEnvironmentVariable("PGT_UNREAL_AES_KEY")!);
        }
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = new Process { StartInfo = start };
        if (!process.Start()) throw new InvalidOperationException("Could not start retoc.");
        var stdout = process.StandardOutput.ReadToEndAsync(token);
        var stderr = process.StandardError.ReadToEndAsync(token);
        await process.WaitForExitAsync(token);
        var output = await stdout;
        var error = await stderr;
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"retoc failed ({process.ExitCode}): {error} {output}".Trim());
        return output;
    }
}