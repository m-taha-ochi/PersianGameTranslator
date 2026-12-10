using System.Net;
using System.Text;
using System.Text.Json;
using PersianGameTranslator.Core.Translation;
using Xunit;

namespace PersianGameTranslator.Core.Tests;

public sealed class SemanticTranslationTests
{
    [Fact]
    public async Task LocresTranslator_PreservesKeysAndWritesSeparateTranslatedFile()
    {
        var root = Path.Combine(Path.GetTempPath(), "pgt-semantic-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var input = Path.Combine(root, "Game.locres.tsv");
        var output = Path.Combine(root, "translated", "Game.locres.tsv.translated.tsv");
        await File.WriteAllTextAsync(input,
            "namespace\tkey\tsource_text\nUI\tGreeting\tHello {PlayerName}\n",
            new UTF8Encoding(false));

        try
        {
            using var client = new HttpClient(new StubHandler(new[] { "سلام {PlayerName}" }));
            var provider = new OpenAiCompatibleTranslationProvider(client,
                "https://api.openai.com/v1/chat/completions", "test-model", "test-key");
            var result = await new UnrealLocresTsvTranslator().TranslateAsync(
                input, output, provider, "Hacker Simulator");

            Assert.Equal(1, result.RowsTranslated);
            Assert.NotEqual(Path.GetFullPath(input), Path.GetFullPath(output));
            var lines = await File.ReadAllLinesAsync(output);
            Assert.Equal("namespace\tkey\tsource_text", lines[0]);
            Assert.Equal("UI\tGreeting\tسلام {PlayerName}", lines[1]);
            Assert.Equal("Hello {PlayerName}", (await File.ReadAllLinesAsync(input))[1].Split('\t')[2]);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task Provider_RejectsMissingApiKeyBeforeSendingRequest()
    {
        using var client = new HttpClient(new StubHandler(Array.Empty<string>()));
        var provider = new OpenAiCompatibleTranslationProvider(client,
            "https://api.openai.com/v1/chat/completions", "test-model", "");
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            provider.TranslateBatchAsync(new[] { "Hello" }, "Test game"));
    }

    private sealed class StubHandler(string[] translations) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var content = JsonSerializer.Serialize(new { translations });
            var payload = JsonSerializer.Serialize(new
            {
                choices = new[] { new { message = new { content } } }
            });
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json")
            });
        }
    }
}
