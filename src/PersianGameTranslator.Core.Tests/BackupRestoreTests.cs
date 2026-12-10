using System.IO.Compression;
using System.Text;
using PersianGameTranslator.Core.Backups;
using Xunit;

namespace PersianGameTranslator.Core.Tests;

public sealed class BackupRestoreTests
{
    [Fact]
    public async Task BackupCanRestoreOriginalFile()
    {
        var temp = Path.Combine(Path.GetTempPath(), "PgtBackupTest-" + Guid.NewGuid().ToString("N"));
        var game = Path.Combine(temp, "game");
        var backups = Path.Combine(temp, "backups");
        Directory.CreateDirectory(game);
        try
        {
            var target = Path.Combine(game, "Data", "dialog.json");
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            await File.WriteAllTextAsync(target, "{\"hello\":\"Hello\"}", Encoding.UTF8);

            var backup = await new BackupService().CreateAsync(game, [target], backups);
            await File.WriteAllTextAsync(target, "{\"hello\":\"سلام\"}", Encoding.UTF8);

            var result = await new RestoreService().RestoreAsync(backup.ArchivePath, game);

            Assert.Equal(1, result.RestoredFiles);
            Assert.Equal("{\"hello\":\"Hello\"}", await File.ReadAllTextAsync(target, Encoding.UTF8));
        }
        finally
        {
            if (Directory.Exists(temp)) Directory.Delete(temp, recursive: true);
        }
    }

    [Fact]
    public async Task RestoreRejectsTamperedBackupWithoutChangingGameFile()
    {
        var temp = Path.Combine(Path.GetTempPath(), "PgtBackupTest-" + Guid.NewGuid().ToString("N"));
        var game = Path.Combine(temp, "game");
        var backups = Path.Combine(temp, "backups");
        Directory.CreateDirectory(game);
        try
        {
            var target = Path.Combine(game, "dialog.txt");
            await File.WriteAllTextAsync(target, "current");
            var backup = await new BackupService().CreateAsync(game, [target], backups);

            using (var archive = ZipFile.Open(backup.ArchivePath, ZipArchiveMode.Update))
            {
                archive.GetEntry("dialog.txt")!.Delete();
                var changed = archive.CreateEntry("dialog.txt");
                await using var stream = changed.Open();
                await using var writer = new StreamWriter(stream);
                await writer.WriteAsync("tampered");
            }

            await Assert.ThrowsAsync<InvalidDataException>(() =>
                new RestoreService().RestoreAsync(backup.ArchivePath, game));
            Assert.Equal("current", await File.ReadAllTextAsync(target));
        }
        finally
        {
            if (Directory.Exists(temp)) Directory.Delete(temp, recursive: true);
        }
    }
}
