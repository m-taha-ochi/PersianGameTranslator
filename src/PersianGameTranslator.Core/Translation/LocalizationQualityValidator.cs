using System.Text.RegularExpressions;

namespace PersianGameTranslator.Core.Translation;

public enum LocalizationIssueSeverity { Warning, Error }
public sealed record LocalizationIssue(string Code, LocalizationIssueSeverity Severity, string Message);
public sealed record LocalizationValidationResult(bool CanApply, IReadOnlyList<LocalizationIssue> Issues);

/// <summary>Blocks unsafe localization rows when placeholders or lightweight markup are damaged.</summary>
public static partial class LocalizationQualityValidator
{
    private static readonly Regex Placeholder = new(
        @"\{\{.*?\}\}|\{[^{}]+\}|%\d*\$?[sdif]|\\[nrt]|\[[A-Za-z][^\]]*\]",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex Tag = new(@"</?([A-Za-z][A-Za-z0-9:_-]*)(?:\s+[^<>]*?)?/?>",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex Brackets = new(@"[()\[\]{}]", RegexOptions.Compiled);

    public static LocalizationValidationResult Validate(string source, string translated)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(translated);
        var issues = new List<LocalizationIssue>();
        if (string.IsNullOrWhiteSpace(translated))
        {
            issues.Add(new("empty-translation", LocalizationIssueSeverity.Error, "ترجمه خالی است."));
            return new(false, issues);
        }

        var sourceTokens = Placeholder.Matches(source).Select(m => m.Value).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        var translatedTokens = Placeholder.Matches(translated).Select(m => m.Value).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        if (!sourceTokens.SequenceEqual(translatedTokens, StringComparer.Ordinal))
            issues.Add(new("placeholder-mismatch", LocalizationIssueSeverity.Error,
                "متغیرها، کدهای قالب‌بندی یا نشانه‌های داخل متن تغییر کرده یا حذف شده‌اند."));

        var sourceTags = Tag.Matches(source).Select(m => m.Value).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        var translatedTags = Tag.Matches(translated).Select(m => m.Value).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        if (!sourceTags.SequenceEqual(translatedTags, StringComparer.Ordinal))
            issues.Add(new("markup-mismatch", LocalizationIssueSeverity.Error,
                "تگ‌های نشانه‌گذاری با متن اصلی مطابقت ندارند."));

        var sourceBrackets = Brackets.Matches(source).Select(m => m.Value).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        var translatedBrackets = Brackets.Matches(translated).Select(m => m.Value).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        if (!sourceBrackets.SequenceEqual(translatedBrackets, StringComparer.Ordinal))
            issues.Add(new("bracket-mismatch", LocalizationIssueSeverity.Warning,
                "تعداد یا نوع پرانتزها و کروشه‌ها تغییر کرده است."));

        if (source.Count(c => c == '\n') != translated.Count(c => c == '\n'))
            issues.Add(new("line-break-mismatch", LocalizationIssueSeverity.Warning,
                "تعداد شکست خطوط با متن اصلی یکسان نیست."));

        return new(!issues.Any(x => x.Severity == LocalizationIssueSeverity.Error), issues);
    }
}
