using System.Reflection;
using System.Text.Json;

namespace PersianGameTranslator.Core.Games;

internal sealed record EngineDetectionResult(GameEngine Engine, int Score, IReadOnlyList<string> Evidence);

internal sealed class EngineDetectionProfile
{
    private static readonly Lazy<IReadOnlyList<Profile>> Profiles = new(LoadProfiles);

    public static EngineDetectionResult Detect(IReadOnlyList<string> relativePaths)
    {
        var normalized = relativePaths.Select(p => "/" + p.Replace('\\', '/').Trim('/')).ToArray();
        var scored = new List<EngineDetectionResult>();

        foreach (var profile in Profiles.Value)
        {
            var evidence = new List<string>();
            var score = 0;
            foreach (var signature in profile.Signatures)
            {
                var matched = signature.Kind switch
                {
                    "pathContains" => normalized.Any(p => p.Contains(signature.Value, StringComparison.OrdinalIgnoreCase)),
                    "fileNameEquals" => normalized.Any(p => Path.GetFileName(p).Equals(signature.Value, StringComparison.OrdinalIgnoreCase)),
                    "fileNameContains" => normalized.Any(p => Path.GetFileName(p).Contains(signature.Value, StringComparison.OrdinalIgnoreCase)),
                    _ => false
                };

                if (!matched) continue;
                score += signature.Weight;
                evidence.Add(profile.DisplayName + ": " + signature.Description);
            }

            if (score >= profile.MinimumScore &&
                Enum.TryParse<GameEngine>(profile.Engine, ignoreCase: true, out var engine))
                scored.Add(new EngineDetectionResult(engine, score, evidence));
        }

        var ordered = scored.OrderByDescending(x => x.Score).ToArray();
        if (ordered.Length == 0 || (ordered.Length > 1 && ordered[0].Score - ordered[1].Score < 2))
            return new EngineDetectionResult(GameEngine.Unknown, 0,
                ordered.Length > 1 ? new[] { "نشانه‌های چند موتور با امتیاز نزدیک پیدا شد؛ تشخیص قطعی انجام نشد." } : Array.Empty<string>());

        return ordered[0];
    }

    private static IReadOnlyList<Profile> LoadProfiles()
    {
        const string resourceName = "PersianGameTranslator.Core.Games.engine-profiles.json";
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException("Engine profile database resource is missing.");
        return JsonSerializer.Deserialize<List<Profile>>(stream, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        }) ?? throw new InvalidOperationException("Engine profile database is empty or invalid.");
    }

    private sealed record Profile(string Engine, string DisplayName, int MinimumScore, List<Signature> Signatures);
    private sealed record Signature(string Kind, string Value, int Weight, string Description);
}
