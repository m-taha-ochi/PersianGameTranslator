using System.Text.RegularExpressions;

namespace PersianGameTranslator.Core.Translation;

/// <summary>Applies approved glossary terms without touching placeholders, markup, or URLs.</summary>
public static class GlossaryApplier
{
    private static readonly Regex Protected = new(
        @"https?://[^\s]+|\{[^{}]*\}|</?[^>]+>|%\d*\$?[sdif]",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static string Apply(string text, IEnumerable<GlossaryEntry> glossary)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(glossary);

        var terms = glossary
            .Where(x => !string.IsNullOrWhiteSpace(x.Source) && !string.IsNullOrWhiteSpace(x.Persian))
            .OrderByDescending(x => x.Source.Length)
            .ToArray();
        if (terms.Length == 0 || text.Length == 0) return text;

        string ReplaceTerms(string segment)
        {
            foreach (var term in terms)
            {
                var pattern = $@"(?<![\p{{L}}\p{{N}}_]){Regex.Escape(term.Source)}(?![\p{{L}}\p{{N}}_])";
                segment = Regex.Replace(segment, pattern, _ => term.Persian,
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            }
            return segment;
        }

        var result = new System.Text.StringBuilder(text.Length);
        var position = 0;
        foreach (Match match in Protected.Matches(text))
        {
            result.Append(ReplaceTerms(text[position..match.Index]));
            result.Append(match.Value);
            position = match.Index + match.Length;
        }
        result.Append(ReplaceTerms(text[position..]));
        return result.ToString();
    }
}
