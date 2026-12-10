using Xunit;
using PersianGameTranslator.Core.Games;

namespace PersianGameTranslator.Core.Tests;

public sealed class UnrealPakTextExtractorTests
{
    [Fact]
    public async Task Extraction_RejectsOutputInsideGameDirectory()
    {
        var root = Path.Combine(Path.GetTempPath(), "pgt-pak-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var output = Path.Combine(root, "extracted");
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                new UnrealPakTextExtractor().ExtractTextFilesAsync(root, output));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task Extraction_EmptyGameDirectoryReturnsEmptyResult()
    {
        var root = Path.Combine(Path.GetTempPath(), "pgt-pak-test-" + Guid.NewGuid().ToString("N"));
        var output = root + "-output";
        Directory.CreateDirectory(root);
        try
        {
            var result = await new UnrealPakTextExtractor().ExtractTextFilesAsync(root, output);
            Assert.Equal(0, result.ArchivesDiscovered);
            Assert.Equal(0, result.TextFilesExtracted);
            Assert.True(result.Warnings.Count > 0);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
            if (Directory.Exists(output)) Directory.Delete(output, recursive: true);
        }
    }
}
