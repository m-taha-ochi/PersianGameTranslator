using System.Buffers.Binary;

namespace PersianGameTranslator.Core.Games;

/// <summary>
/// Reads only the tail of a PAK file to locate and validate the Unreal PakInfo footer.
/// It does not decrypt, unpack, or modify the archive.
/// </summary>
public sealed class PakArchiveInspector
{
    private const uint PakMagic = 0x5A6F12E1;
    private const int FooterFixedSize = 45;
    private const int TailBytesToRead = 1024 * 1024;

    public async Task<PakArchiveInfo> InspectAsync(string path, CancellationToken cancellationToken = default)
    {
        var info = new FileInfo(path);
        if (!info.Exists)
            return new(path, 0, PakIndexStatus.Invalid, null, null, "فایل پیدا نشد.");

        if (info.Length < FooterFixedSize)
            return new(path, info.Length, PakIndexStatus.Invalid, null, null, "فایل برای داشتن سربرگ PAK معتبر بیش از حد کوچک است.");

        var length = (int)Math.Min(info.Length, TailBytesToRead);
        var tail = new byte[length];
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
            64 * 1024, FileOptions.Asynchronous | FileOptions.RandomAccess);
        stream.Seek(-length, SeekOrigin.End);
        await stream.ReadExactlyAsync(tail, cancellationToken);

        // PakInfo stores the magic as a little-endian uint. Search from the end because
        // some engine versions append optional data after the main footer.
        for (var i = tail.Length - FooterFixedSize; i >= 0; i--)
        {
            if (BinaryPrimitives.ReadUInt32LittleEndian(tail.AsSpan(i, 4)) != PakMagic)
                continue;

            var version = BinaryPrimitives.ReadInt32LittleEndian(tail.AsSpan(i + 4, 4));
            var indexOffset = BinaryPrimitives.ReadInt64LittleEndian(tail.AsSpan(i + 8, 8));
            var indexSize = BinaryPrimitives.ReadInt64LittleEndian(tail.AsSpan(i + 16, 8));
            var encryptedFlag = tail[i + 44];

            if (version is < 1 or > 12 || indexOffset < 0 || indexSize <= 0 ||
                indexOffset > info.Length || indexSize > info.Length - indexOffset ||
                encryptedFlag > 1)
                continue;

            var status = encryptedFlag == 1 ? PakIndexStatus.Encrypted : PakIndexStatus.NotEncrypted;
            var message = encryptedFlag == 1
                ? "فهرست PAK رمزنگاری‌شده است؛ برای خواندن آن به کلید معتبر بازی نیاز است."
                : "فهرست PAK طبق پرچم سربرگ رمزنگاری نشده؛ مرحله بعد می‌تواند بررسی سازگاری و فهرست‌خوانی باشد.";
            return new(path, info.Length, status, version, indexSize, message);
        }

        return new(path, info.Length, PakIndexStatus.Unknown, null, null,
            "امضای معتبر PakInfo در انتهای فایل پیدا نشد؛ ممکن است نسخه/ساختار متفاوت باشد یا فایل PAK نباشد.");
    }
}
