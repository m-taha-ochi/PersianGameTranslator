using PersianGameTranslator.Core.Translation;
using Xunit;

namespace PersianGameTranslator.Core.Tests;

public sealed class PersianLocalizationTests
{
    [Fact]
    public void Normalizer_UsesPersianLettersAndZwnj_WithoutChangingTokens()
    {
        var result = PersianTextProcessor.Normalize("مي رود، كليد {player} و 12");
        Assert.Contains("می‌رود", result.Text);
        Assert.Contains("کلید", result.Text);
        Assert.Contains("{player}", result.Text);
        Assert.Contains("12", result.Text);
    }

    [Fact]
    public void Normalizer_DoesNotInsertSpacesIntoUrls()
    {
        var result = PersianTextProcessor.Normalize("لینک https://example.com/page را ببین.");
        Assert.Contains("https://example.com/page", result.Text);
    }

    [Fact]
    public void Normalizer_DoesNotChangeNumbersInsideUrls()
    {
        var result = PersianTextProcessor.Normalize("برو به https://example.com/level12", convertDigits: true);
        Assert.Contains("https://example.com/level12", result.Text);
    }

    [Fact]
    public void Normalizer_CanConvertDigits()
    {
        var result = PersianTextProcessor.Normalize("مرحله 12", convertDigits: true);
        Assert.Contains("۱۲", result.Text);
    }

    [Fact]
    public void QualityValidator_BlocksMissingPlaceholders()
    {
        var result = LocalizationQualityValidator.Validate("Hello {player}", "سلام");
        Assert.False(result.CanApply);
        Assert.Contains(result.Issues, issue => issue.Code == "placeholder-mismatch");
    }

    [Fact]
    public void QualityValidator_AllowsMatchingPlaceholders()
    {
        var result = LocalizationQualityValidator.Validate("Hello {player}", "سلام {player}");
        Assert.True(result.CanApply);
    }

    [Fact]
    public async Task LocalizationMemory_PersistsApprovedTranslationAndGlossary()
    {
        var root = Path.Combine(Path.GetTempPath(), "PGT-tests", Guid.NewGuid().ToString("N"));
        try
        {
            var memory = new LocalizationMemory(root);
            await memory.SaveApprovedTranslationAsync("Start Game", "شروع بازی", "main-menu");
            await memory.SaveGlossaryTermAsync(new GlossaryEntry("Health Potion", "معجون سلامتی", "item"));
            Assert.Equal("شروع بازی", await memory.FindApprovedTranslationAsync("Start Game", "main-menu"));
            Assert.Contains(await memory.ReadGlossaryAsync(), item => item.Source == "Health Potion");
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }
    [Fact]
    public void GlossaryApplier_ReplacesLongestTermsAndPreservesTokensMarkupAndUrls()
    {
        var glossary = new[]
        {
            new GlossaryEntry("Health", "سلامتی", ""),
            new GlossaryEntry("Health Potion", "معجون سلامتی", "")
        };

        var result = GlossaryApplier.Apply(
            "Use Health Potion with {Health} <b>Health</b> https://game.test/Health",
            glossary);

        Assert.Equal("Use معجون سلامتی with {Health} <b>Health</b> https://game.test/Health", result);
    }

}
