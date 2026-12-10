using PersianGameTranslator.Core.Games;

namespace PersianGameTranslator.Core.Tests;

public sealed class EngineDetectionProfileTests
{
    [Fact]
    public void DetectsUnityFromStrongRuntimeSignatures()
    {
        var result = EngineDetectionProfile.Detect(["Game.exe", "UnityPlayer.dll", "Game_Data/globalgamemanagers"]);

        Assert.Equal(GameEngine.Unity, result.Engine);
        Assert.True(result.Score >= 5);
        Assert.NotEmpty(result.Evidence);
    }

    [Fact]
    public void DetectsUnrealFromPakDirectory()
    {
        var result = EngineDetectionProfile.Detect(["Game.exe", "Game/Content/Paks/game-Windows.pak"]);

        Assert.Equal(GameEngine.UnrealEngine, result.Engine);
    }

    [Fact]
    public void DetectsGodotFromProjectMarker()
    {
        var result = EngineDetectionProfile.Detect(["Game.exe", "project.godot"]);

        Assert.Equal(GameEngine.Godot, result.Engine);
    }

    [Theory]
    [InlineData("patch.pck")]
    [InlineData("script.rpa")]
    public void WeakArchiveSignatureAloneDoesNotIdentifyEngine(string fileName)
    {
        var result = EngineDetectionProfile.Detect(["Game.exe", fileName]);

        Assert.Equal(GameEngine.Unknown, result.Engine);
    }

    [Fact]
    public void AmbiguousEngineEvidenceReturnsUnknown()
    {
        var result = EngineDetectionProfile.Detect([
            "UnityPlayer.dll", "globalgamemanagers",
            "Game/Content/Paks/game-Windows.pak", "Game/Engine/Binaries/Win64/UnrealEditor.exe",
            "Game/Content/Paks/global.utoc"
        ]);

        Assert.Equal(GameEngine.Unknown, result.Engine);
        Assert.Contains(result.Evidence, item => item.Contains("چند موتور"));
    }
}