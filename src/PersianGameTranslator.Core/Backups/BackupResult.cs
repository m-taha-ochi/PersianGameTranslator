namespace PersianGameTranslator.Core.Backups;

public sealed record BackupFileEntry(string RelativePath, string Sha256, long Length);

public sealed record BackupResult(
    string ArchivePath,
    DateTimeOffset CreatedAt,
    IReadOnlyList<BackupFileEntry> Files);
