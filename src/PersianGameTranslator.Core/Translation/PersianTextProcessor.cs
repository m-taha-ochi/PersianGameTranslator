using System.Text;
using System.Text.RegularExpressions;

namespace PersianGameTranslator.Core.Translation;

public sealed record PersianTextIssue(string Code, string Message, int Count);
public sealed record PersianTextReport(string Text, IReadOnlyList<PersianTextIssue> Issues);

/// <summary>
/// Conservative, deterministic Persian typography and orthography normalization.
/// This is not a machine translator: it never invents or replaces semantic content.
/// </summary>
public static class PersianTextProcessor
{
    private static readonly Regex Protected = new(
        @"https?://[^\s<>]+|www\.[^\s<>]+|\{\{.*?\}\}|\{[^{}]+\}|%\d*\$?[sdif]|<[^>]+>|\[[^\]]+\]|\\[nrt]",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex MultiSpace = new(@"[ \t]{2,}", RegexOptions.Compiled);
    private static readonly Regex SpaceBeforePunctuation = new(@"\s+([،؛؟.!:])", RegexOptions.Compiled);
    private static readonly Regex SpaceAfterPunctuation = new(@"([،؛؟.!:])(?=[\u0600-\u06FF])", RegexOptions.Compiled);
    private static readonly Regex MiPrefix = new(@"(?<![\p{L}\u200c])(ن?می)\s+(?=[\p{L}])", RegexOptions.Compiled);
    private static readonly Regex PluralSuffix = new(@"(?<=[\p{L}]) (ها|های|هایی|تر|ترین)\b", RegexOptions.Compiled);

    public static PersianTextReport Normalize(string input, bool convertDigits = false)
    {
        ArgumentNullException.ThrowIfNull(input);
        var issues = new List<PersianTextIssue>();
        var tokens = new List<string>();
        var protectedText = Protected.Replace(input, match =>
        {
            var marker = $"\uE000PGT{tokens.Count:D5}\uE001";
            tokens.Add(match.Value);
            return marker;
        });

        var text = protectedText.Normalize(NormalizationForm.FormC);
        text = ReplaceAndCount(text, @"[يى]", "ی", "arabic-yeh", "حروف عربی «ي/ى» به «ی» فارسی تبدیل شد.", issues);
        text = ReplaceAndCount(text, "ك", "ک", "arabic-kaf", "کاف عربی به کاف فارسی تبدیل شد.", issues);
        text = ReplaceAndCount(text, "ـ", "", "tatweel", "کشیده‌های تزئینی حذف شد.", issues);
        text = ReplaceAndCount(text, @"[\u064b-\u065f\u0670]", "", "arabic-diacritics", "اعراب غیرضروری حذف شد.", issues);
        text = ReplaceAndCount(text, "[,،]", "،", "comma", "ویرگول یکدست شد.", issues);
        text = ReplaceAndCount(text, ";", "؛", "semicolon", "نقطه‌ویرگول فارسی شد.", issues);
        text = ReplaceAndCount(text, @"\?", "؟", "question-mark", "علامت سؤال فارسی شد.", issues);

        var before = text;
        text = MiPrefix.Replace(text, "$1‌");
        AddIssueIfChanged(before, text, "zwnj-mi", "نیم‌فاصله پیشوند «می/نمی» اصلاح شد.", issues);

        before = text;
        text = PluralSuffix.Replace(text, "‌$1");
        AddIssueIfChanged(before, text, "zwnj-suffix", "نیم‌فاصله پسوندهای رایج فارسی اصلاح شد.", issues);

        text = SpaceBeforePunctuation.Replace(text, "$1");
        text = SpaceAfterPunctuation.Replace(text, "$1 ");
        text = MultiSpace.Replace(text, " ");
        text = Regex.Replace(text, @"[ \t]+([\r\n])", "$1");

        if (convertDigits)
        {
            before = text;
            text = Regex.Replace(text, "[0-9]", match =>
                ((char)('۰' + (match.Value[0] - '0'))).ToString());
            AddIssueIfChanged(before, text, "persian-digits", "رقم‌ها به رقم فارسی تبدیل شدند.", issues);
        }

        for (var i = 0; i < tokens.Count; i++)
            text = text.Replace($"\uE000PGT{i:D5}\uE001", tokens[i], StringComparison.Ordinal);

        return new PersianTextReport(text, issues);
    }

    private static string TokenMarker(int index)
    {
        // Alphabetic marker: digit conversion must never mutate the protected token.
        var value = index;
        var suffix = string.Empty;
        do
        {
            suffix = (char)('A' + value % 26) + suffix;
            value = value / 26 - 1;
        } while (value >= 0);
        return $"\\uE000PGT{suffix}\\uE001";
    }

    private static string ReplaceAndCount(string input, string pattern, string replacement,
        string code, string message, ICollection<PersianTextIssue> issues)
    {
        var count = Regex.Matches(input, pattern).Count;
        if (count == 0) return input;
        issues.Add(new PersianTextIssue(code, message, count));
        return Regex.Replace(input, pattern, replacement);
    }

    private static void AddIssueIfChanged(string before, string after, string code, string message,
        ICollection<PersianTextIssue> issues)
    {
        if (!string.Equals(before, after, StringComparison.Ordinal))
            issues.Add(new PersianTextIssue(code, message, 1));
    }
}
