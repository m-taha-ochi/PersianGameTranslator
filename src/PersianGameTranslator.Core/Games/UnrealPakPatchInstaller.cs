using System.Security.Cryptography;

namespace PersianGameTranslator.Core.Games;

/// <summary>
/// Installs a verified Unreal patch PAK beside its source archive using a same-volume atomic move.
/// It never overwrites an existing file; a unique patch name is required.
/// </summary>
public sealed class UnrealPakPatchInstaller
{
    public async Task<string> InstallAsync(
        string sourcePak,
        string generatedPatchPak,
        CancellationToken cancellationToken = default)
    {
        var source = Path.GetFullPath(sourcePak);
        var patch = Path.GetFullPath(generatedPatchPak);
        if (!File.Exists(source)) throw new FileNotFoundException("Source PAK was not found.", source);
        if (!File.Exists(patch)) throw new FileNotFoundException("Generated patch PAK was not found.", patch);
        if (!Path.GetFileName(patch).EndsWith("_P.pak", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Generated patch filename must end with _P.pak.");

        var destination = Path.Combine(Path.GetDirectoryName(source)!, Path.GetFileName(patch));
        if (File.Exists(destination))
            throw new IOException("A patch with this name already exists in the game directory; refusing to overwrite it.");

        var sourceInfo = new FileInfo(patch);
        if (sourceInfo.Length < 64) throw new InvalidDataException("Generated patch PAK is unexpectedly small.");
        var driveRoot = Path.GetPathRoot(destination);
        if (string.IsNullOrWhiteSpace(driveRoot)) throw new IOException("Could not identify the game drive.");
        var drive = new DriveInfo(driveRoot);
        if (!drive.IsReady || drive.AvailableFreeSpace < sourceInfo.Length + 8L * 1024 * 1024)
            throw new IOException("There is not enough free space to stage the patch safely.");

        var temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        var movedIntoGame = false;
        try
        {
            await using (var input = new FileStream(patch, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024, true))
            await using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 1024 * 1024, true))
            {
                var expected = await SHA256.HashDataAsync(input, cancellationToken);
                input.Position = 0;
                await input.CopyToAsync(output, cancellationToken);
                await output.FlushAsync(cancellationToken);
                output.Flush(flushToDisk: true);
                output.Position = 0;
                var actual = await SHA256.HashDataAsync(output, cancellationToken);
                if (!CryptographicOperations.FixedTimeEquals(expected, actual))
                    throw new InvalidDataException("Patch PAK hash changed while staging.");
            }

            // Same-directory move is atomic on the game volume. No source archive is replaced.
            File.Move(temporary, destination, overwrite: false);
            movedIntoGame = true;
            await using var installed = new FileStream(destination, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024, true);
            var installedHash = await SHA256.HashDataAsync(installed, cancellationToken);
            await using var original = new FileStream(patch, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024, true);
            var originalHash = await SHA256.HashDataAsync(original, cancellationToken);
            if (!CryptographicOperations.FixedTimeEquals(installedHash, originalHash))
            {
                File.Delete(destination);
                throw new InvalidDataException("Installed patch PAK failed post-copy SHA-256 verification.");
            }
            return destination;
        }
        catch
        {
            if (File.Exists(temporary)) File.Delete(temporary);
            if (movedIntoGame && File.Exists(destination)) File.Delete(destination);
            throw;
        }
    }

    public static void Rollback(string installedPatchPath)
    {
        var path = Path.GetFullPath(installedPatchPath);
        if (File.Exists(path)) File.Delete(path);
    }
}
