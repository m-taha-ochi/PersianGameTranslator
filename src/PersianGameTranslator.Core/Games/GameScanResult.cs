namespace PersianGameTranslator.Core.Games;

public enum GameEngine
{
    Unknown,
    UnrealEngine,
    Unity,
    Godot,
    GameMaker,
    RpgMaker,
    RenPy,
    CryEngine,
    CocosCreator,
    Defold,
    Construct3
}

public enum DetectionConfidence { Low, Medium, High }

public sealed record TextFileCandidate(
    string RelativePath,
    long SizeBytes,
    string Encoding,
    bool LooksLikeLocalization,
    string Sample);

public sealed record GameScanResult(
    string RootPath,
    string ExecutablePath,
    GameEngine Engine,
    DetectionConfidence Confidence,
    IReadOnlyList<string> DetectionEvidence,
    IReadOnlyList<TextFileCandidate> TextCandidates,
    int FilesInspected,
    IReadOnlyList<string> Warnings,
    DateTimeOffset ScannedAt,
    IReadOnlyList<PakArchiveInfo> PakArchives);

public enum PakIndexStatus { Invalid, Unknown, NotEncrypted, Encrypted }

public sealed record PakArchiveInfo(
    string Path,
    long SizeBytes,
    PakIndexStatus IndexStatus,
    int? PakVersion,
    long? IndexSizeBytes,
    string Message);
