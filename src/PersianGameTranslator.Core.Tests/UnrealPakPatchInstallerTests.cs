using PersianGameTranslator.Core.Games;
using Xunit;

namespace PersianGameTranslator.Core.Tests;

public sealed class UnrealPakPatchInstallerTests
{
    [Fact]
    public async Task Install_CopiesPatchBesideSourceAndPreservesSourceArchive()
    {
        var root = Path.Combine(Path.GetTempPath(), "PGT-PakInstall-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var source = Path.Combine(root, "pakchunk0-Windows.pak");
            var patch = Path.Combine(root, "Game_Persian_20261210_P.pak");
            var sourceBytes = Enumerable.Range(0, 256).Select(i => (byte)i).ToArray();
            var patchBytes = Enumerable.Range(0, 512).Select(i => (byte)(255 - i % 256)).ToArray();
            await File.WriteAllBytesAsync(source, sourceBytes);
            await File.WriteAllBytesAsync(patch, patchBytes);

            var installed = await new UnrealPakPatchInstaller().InstallAsync(source, patch);

            Assert.Equal(Path.Combine(root, Path.GetFileName(patch)), installed);
            Assert.Equal(sourceBytes, await File.ReadAllBytesAsync(source));
            Assert.Equal(patchBytes, await File.ReadAllBytesAsync(installed));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task Install_RefusesToOverwriteExistingPatch()
    {
        var root = Path.Combine(Path.GetTempPath(), "PGT-PakInstall-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var source = Path.Combine(root, "pakchunk0-Windows.pak");
            var patch = Path.Combine(root, "Game_Persian_20261210_P.pak");
            var destination = Path.Combine(root, Path.GetFileName(patch));
            await File.WriteAllBytesAsync(source, new byte[128]);
            await File.WriteAllBytesAsync(patch, new byte[128]);
            var sentinel = new byte[] { 1, 2, 3, 4 };
            await File.WriteAllBytesAsync(destination, sentinel);

            await Assert.ThrowsAsync<IOException>(() =>
                new UnrealPakPatchInstaller().InstallAsync(source, patch));
            Assert.Equal(sentinel, await File.ReadAllBytesAsync(destination));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task Install_RejectsNonPatchFilename()
    {
        var root = Path.Combine(Path.GetTempPath(), "PGT-PakInstall-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var source = Path.Combine(root, "base.pak");
            var patch = Path.Combine(root, "translated.pak");
            await File.WriteAllBytesAsync(source, new byte[128]);
            await File.WriteAllBytesAsync(patch, new byte[128]);
            await Assert.ThrowsAsync<InvalidDataException>(() =>
                new UnrealPakPatchInstaller().InstallAsync(source, patch));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }
}
