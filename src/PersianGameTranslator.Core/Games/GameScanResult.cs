namespace PersianGameTranslator.Core.Games;

public enum GameEngine
{
    Unknown,
    UnrealEngine
}

public sealed record GameScanResult(
    string RootPath,
    GameEngine Engine,
    string? ProjectFile,
    string? ProjectName,
    string? EngineVersion,
    bool HasPakFiles,
    bool HasIoStoreFiles,
    IReadOnlyList<string> Executables,
    IReadOnlyList<string> Warnings,
    DateTimeOffset ScannedAt);
