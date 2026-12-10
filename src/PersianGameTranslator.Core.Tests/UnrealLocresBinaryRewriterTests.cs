using System.Text;
using PersianGameTranslator.Core.Games;
using Xunit;

namespace PersianGameTranslator.Core.Tests;

public sealed class UnrealLocresBinaryRewriterTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public async Task RewritesPersianTextAndPreservesOriginal(int version)
    {
        var root = Path.Combine(Path.GetTempPath(), "pgt-locres-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var original = Path.Combine(root, "source.locres");
        var tsv = Path.Combine(root, "translated.tsv");
        var output = Path.Combine(root, "out.locres");
        var bytes = CreateFixture((byte)version);
        await File.WriteAllBytesAsync(original, bytes);
        await File.WriteAllTextAsync(tsv, "namespace\tkey\tsource_text\nUI\tGreeting\tسلام {PlayerName}\n", new UTF8Encoding(false));
        try
        {
            var count = await new UnrealLocresBinaryRewriter().RewriteFromTsvAsync(original, tsv, output);
            Assert.Equal(1, count);
            Assert.Equal(bytes, await File.ReadAllBytesAsync(original));
            var rewritten = await File.ReadAllBytesAsync(output);
            Assert.True(rewritten.AsSpan().IndexOf(Encoding.Unicode.GetBytes("سلام {PlayerName}\0")) >= 0);
            Assert.NotEqual(bytes, rewritten);
        }
        finally { Directory.Delete(root, true); }
    }

    private static byte[] CreateFixture(byte version)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        if (version >= 1)
        {
            writer.Write(new byte[] { 0x0E,0x14,0x74,0x75,0x67,0x4A,0x03,0xFC,0x4A,0x15,0x90,0x9D,0xC3,0x37,0x7F,0x1B });
            writer.Write(version);
            writer.Write(-1L);
        }
        if (version >= 2) writer.Write(1u);
        writer.Write(1u);
        if (version >= 2) writer.Write(0x11223344u);
        WriteFString(writer, "UI");
        writer.Write(1u);
        if (version >= 2) writer.Write(0x55667788u);
        WriteFString(writer, "Greeting");
        writer.Write(0xAABBCCDDu);
        if (version >= 1) writer.Write(0);
        else WriteFString(writer, "Hello {PlayerName}");
        if (version >= 1)
        {
            var lutOffset = stream.Position;
            writer.Write(1u);
            WriteFString(writer, "Hello {PlayerName}");
            if (version >= 2) writer.Write(1);
            var end = stream.Position;
            stream.Position = 17;
            writer.Write(lutOffset);
            stream.Position = end;
        }
        writer.Flush();
        return stream.ToArray();
    }

    private static void WriteFString(BinaryWriter writer, string value)
    {
        if (value.All(c => c <= 0x7F))
        {
            var bytes = Encoding.ASCII.GetBytes(value + "\0");
            writer.Write(bytes.Length);
            writer.Write(bytes);
        }
        else
        {
            var bytes = Encoding.Unicode.GetBytes(value + "\0");
            writer.Write(-(bytes.Length / 2));
            writer.Write(bytes);
        }
    }
}