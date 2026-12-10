using PersianGameTranslator.Core.Games;
using Xunit;

namespace PersianGameTranslator.Core.Tests;

public sealed class LooseTextWriterTests
{
    [Fact]
    public async Task ApplyAsync_ReplacesOnlyEditedLooseTextFile()
    {
        var root = Path.Combine(Path.GetTempPath(), "pgt-writer-" + Guid.NewGuid().ToString("N"));
        var workspace = root + "-workspace";
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(workspace);
        try
        {
            await File.WriteAllTextAsync(Path.Combine(root, "dialog.json"), "{\"line\":\"Hello\"}");
            await File.WriteAllTextAsync(Path.Combine(workspace, "dialog.json"), "{\"line\":\"سلام\"}");

            var count = await new LooseTextWriter().ApplyAsync(root, workspace, new[] { "dialog.json" });

            Assert.Equal(1, count);
            Assert.Equal("{\"line\":\"سلام\"}", await File.ReadAllTextAsync(Path.Combine(root, "dialog.json")));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
            if (Directory.Exists(workspace)) Directory.Delete(workspace, true);
        }
    }

    [Fact]
    public async Task ApplyAsync_RejectsPackedArchiveWriterFormats()
    {
        var root = Path.Combine(Path.GetTempPath(), "pgt-writer-" + Guid.NewGuid().ToString("N"));
        var workspace = root + "-workspace";
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(workspace);
        try
        {
            await File.WriteAllTextAsync(Path.Combine(root, "pakchunk0.pak"), "original");
            await File.WriteAllTextAsync(Path.Combine(workspace, "pakchunk0.pak"), "edited");

            await Assert.ThrowsAsync<NotSupportedException>(() =>
                new LooseTextWriter().ApplyAsync(root, workspace, new[] { "pakchunk0.pak" }));
            Assert.Equal("original", await File.ReadAllTextAsync(Path.Combine(root, "pakchunk0.pak")));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
            if (Directory.Exists(workspace)) Directory.Delete(workspace, true);
        }
    }

    [Fact]
    public async Task ApplyAsync_RejectsTraversal()
    {
        var root = Path.Combine(Path.GetTempPath(), "pgt-writer-" + Guid.NewGuid().ToString("N"));
        var workspace = root + "-workspace";
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(workspace);
        try
        {
            await Assert.ThrowsAsync<InvalidDataException>(() =>
                new LooseTextWriter().ApplyAsync(root, workspace, new[] { "../outside.txt" }));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
            if (Directory.Exists(workspace)) Directory.Delete(workspace, true);
        }
    }
}
