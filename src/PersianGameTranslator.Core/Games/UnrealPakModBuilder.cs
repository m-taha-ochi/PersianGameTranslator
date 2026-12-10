using System.Diagnostics;
using System.Globalization;

namespace PersianGameTranslator.Core.Games;

public sealed record UnrealPakModBuildResult(string OutputPak, string PakVersion, string MountPoint, int FilesPacked);

/// <summary>Builds a separate Unreal patch PAK using repak. It never edits the source archive.</summary>
public sealed class UnrealPakModBuilder
{
    public async Task<UnrealPakModBuildResult> BuildPatchAsync(
        string repakExecutable, string sourcePak, string patchFilesDirectory, string outputPak,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(repakExecutable)) throw new FileNotFoundException("repak.exe was not found.", repakExecutable);
        if (!File.Exists(sourcePak)) throw new FileNotFoundException("Source PAK was not found.", sourcePak);
        if (!Directory.Exists(patchFilesDirectory)) throw new DirectoryNotFoundException("Patch staging folder was not found.");
        var patchRoot = Path.GetFullPath(patchFilesDirectory);
        var files = Directory.EnumerateFiles(patchRoot, "*", SearchOption.AllDirectories).ToArray();
        if (files.Length == 0) throw new InvalidOperationException("There are no translated binary resources to pack.");
        if (!Path.GetFileName(outputPak).EndsWith("_P.pak", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Patch PAK filename must end with _P.pak.", nameof(outputPak));
        if (File.Exists(Path.ChangeExtension(sourcePak, ".sig")))
            throw new NotSupportedException("The source PAK has a detached signature file; this builder does not generate signed PAK signatures.");

        var info = await RunAsync(repakExecutable, new[] { "info", Path.GetFullPath(sourcePak) }, cancellationToken, useGameKey: true);
        var version = ReadValue(info, "version");
        var mountPoint = ReadValue(info, "mount point");
        if (ReadValue(info, "encrypted index").Equals("true", StringComparison.OrdinalIgnoreCase))
            throw new NotSupportedException("The source PAK uses an encrypted index; this builder cannot preserve the game's index-encryption policy.");
        if (string.IsNullOrWhiteSpace(version) || !IsSupportedVersion(version))
            throw new NotSupportedException("repak returned an unknown PAK version: " + version);
        if (!IsSafeMountPoint(mountPoint))
            throw new NotSupportedException("The source PAK mount point is not a supported Unreal relative mount path: " + mountPoint);

        // repak list strips the standard ../../../ prefix. Decide whether CUE4Parse
        // exported paths relative to the game root or relative to this PAK mount point.
        var sourceListing = await RunAsync(repakExecutable, new[] { "list", Path.GetFullPath(sourcePak) }, cancellationToken, useGameKey: true);
        var sourcePaths = sourceListing.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(NormalizeStagedPath).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var stagedPaths = files.Select(f => NormalizeStagedPath(Path.GetRelativePath(patchRoot, f))).ToArray();
        var mountRelative = mountPoint[9..].Trim('/');
        var pathsAreRootRelative = stagedPaths.All(sourcePaths.Contains);
        var pathsAreMountRelative = stagedPaths.All(path =>
            sourcePaths.Contains(string.IsNullOrEmpty(mountRelative) ? path : mountRelative + "/" + path));
        if (!pathsAreRootRelative && !pathsAreMountRelative)
            throw new InvalidDataException("Staged virtual paths do not all match the selected source PAK and its mount point.");
        var patchMountPoint = pathsAreRootRelative ? "../../../" : mountPoint;
        var expectedOutputPaths = pathsAreRootRelative
            ? stagedPaths
            : stagedPaths.Select(path => string.IsNullOrEmpty(mountRelative) ? path : mountRelative + "/" + path).ToArray();

        var pathHashSeed = 0UL;
        if (version is "V10" or "V11")
        {
            var seedText = ReadValue(info, "path hash seed");
            var match = System.Text.RegularExpressions.Regex.Match(seedText, @"^Some\((?:0x)?([0-9A-Fa-f]{1,16})\)$");
            if (match.Success)
            {
                if (!ulong.TryParse(match.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out pathHashSeed))
                    throw new InvalidDataException("Could not parse source PAK path hash seed.");
            }
            else if (!seedText.Equals("None", StringComparison.OrdinalIgnoreCase) &&
                     !System.Text.RegularExpressions.Regex.IsMatch(seedText, "^[0-9A-Fa-f]{1,16}$"))
                throw new InvalidDataException("Source PAK path hash seed is missing; refusing to build a potentially incompatible patch.");
            else if (!seedText.Equals("None", StringComparison.OrdinalIgnoreCase))
                pathHashSeed = ulong.Parse(seedText, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        }

        var fullOutput = Path.GetFullPath(outputPak);
        Directory.CreateDirectory(Path.GetDirectoryName(fullOutput)!);
        if (File.Exists(fullOutput)) throw new IOException("Output patch PAK already exists; choose a new output name.");
        try
        {
            await RunAsync(repakExecutable, new[] { "pack", patchRoot, "-m", patchMountPoint, "--version", version, "-s", pathHashSeed.ToString(CultureInfo.InvariantCulture), fullOutput }, cancellationToken);
            if (!File.Exists(fullOutput) || new FileInfo(fullOutput).Length < 64)
                throw new InvalidDataException("repak did not produce a valid-sized PAK output.");
            var verifyInfo = await RunAsync(repakExecutable, new[] { "info", fullOutput }, cancellationToken);
            if (!ReadValue(verifyInfo, "version").Equals(version, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Built PAK version does not match the source PAK version.");
            if (!ReadValue(verifyInfo, "mount point").Equals(patchMountPoint, StringComparison.Ordinal))
                throw new InvalidDataException("Built PAK mount point does not match the selected patch mount point.");
            if (version is "V10" or "V11")
            {
                var builtSeed = ReadValue(verifyInfo, "path hash seed");
                if (!builtSeed.Contains(pathHashSeed.ToString("X", CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Built PAK path hash seed does not match the source PAK.");
            }
            var listing = await RunAsync(repakExecutable, new[] { "list", fullOutput }, cancellationToken);
            var expected = expectedOutputPaths.ToHashSet(StringComparer.OrdinalIgnoreCase);
            var listed = listing.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(NormalizeStagedPath).ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (expected.Any(path => !listed.Contains(path)))
                throw new InvalidDataException("Built PAK verification did not find every staged file.");
            return new(fullOutput, version, patchMountPoint, files.Length);
        }
        catch
        {
            if (File.Exists(fullOutput)) File.Delete(fullOutput);
            throw;
        }
    }

    private static string NormalizeStagedPath(string path)
    {
        var normalized = path.Replace('\\', '/').Trim('/');
        var segments = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0 || segments.Any(part => part is "." or ".." || part.Contains(':')))
            throw new InvalidDataException("Unsafe PAK virtual path: " + path);
        return string.Join('/', segments);
    }

    private static bool IsSupportedVersion(string version) => version is
        "V1" or "V2" or "V3" or "V4" or "V5" or "V6" or "V7" or "V8A" or "V8B" or "V9" or "V10" or "V11";

    private static bool IsSafeMountPoint(string mountPoint)
    {
        if (string.IsNullOrWhiteSpace(mountPoint) || !mountPoint.StartsWith("../../../", StringComparison.Ordinal)) return false;
        if (mountPoint.Contains('\\') || mountPoint.Contains(':')) return false;
        var segments = mountPoint.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length < 3 || segments[0] != ".." || segments[1] != ".." || segments[2] != "..")
            return false;
        return segments.Skip(3).All(part => part is not ("." or "..") && !part.Contains(':'));
    }

    private static string ReadValue(string output, string key)
    {
        foreach (var line in output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var split = line.IndexOf(':');
            if (split > 0 && line[..split].Trim().Equals(key, StringComparison.OrdinalIgnoreCase))
                return line[(split + 1)..].Trim();
        }
        return string.Empty;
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
        if (!process.Start()) throw new InvalidOperationException("Could not start repak.");
        var stdout = process.StandardOutput.ReadToEndAsync(token);
        var stderr = process.StandardError.ReadToEndAsync(token);
        await process.WaitForExitAsync(token);
        var output = await stdout;
        var error = await stderr;
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"repak failed ({process.ExitCode}): {error} {output}".Trim());
        return output;
    }
}