using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace PersianGameTranslator.Core.Translation;

public sealed class OpenAiCompatibleTranslationProvider
{
    private readonly HttpClient _http;
    private readonly string _endpoint;
    private readonly string _model;
    private readonly string _apiKey;

    public OpenAiCompatibleTranslationProvider(
        HttpClient? httpClient = null,
        string? endpoint = null,
        string? model = null,
        string? apiKey = null)
    {
        _http = httpClient ?? new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
        _endpoint = endpoint ?? Environment.GetEnvironmentVariable("PGT_TRANSLATION_ENDPOINT")
            ?? "https://api.openai.com/v1/chat/completions";
        _model = model ?? Environment.GetEnvironmentVariable("PGT_TRANSLATION_MODEL") ?? "gpt-4o-mini";
        _apiKey = apiKey ?? Environment.GetEnvironmentVariable("PGT_OPENAI_API_KEY") ?? string.Empty;
        if (!Uri.TryCreate(_endpoint, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && !uri.IsLoopback))
            throw new ArgumentException("Translation endpoint must use HTTPS (HTTP is allowed only for localhost).", nameof(endpoint));
    }

    public async Task<IReadOnlyList<string>> TranslateBatchAsync(
        IReadOnlyList<string> sourceTexts,
        string gameContext,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_apiKey))
            throw new InvalidOperationException(
                "کلید سرویس ترجمه تنظیم نشده است. متغیر محیطی PGT_OPENAI_API_KEY را در ویندوز تنظیم و برنامه را دوباره اجرا کنید.");
        if (sourceTexts.Count == 0) return Array.Empty<string>();
        if (sourceTexts.Count > 30)
            throw new ArgumentOutOfRangeException(nameof(sourceTexts), "هر درخواست حداکثر ۳۰ رشته می‌پذیرد.");

        var system = """
            You are a professional video-game localization translator.
            Translate every supplied English game string into natural, concise Persian (Farsi).
            Return ONLY a JSON object with one property "translations", an array of strings in the exact input order and exact same length.
            Preserve every placeholder, printf token, brace token, markup tag, escape sequence, URL, identifier, and command exactly.
            Do not explain, add notes, omit entries, merge entries, or translate code/commands.
            Use Persian script for human-readable prose; keep technical terms consistent and concise.
            """;
        var user = JsonSerializer.Serialize(new { game = gameContext, sourceTexts });
        var body = new
        {
            model = _model,
            temperature = 0.15,
            response_format = new { type = "json_object" },
            messages = new object[]
            {
                new { role = "system", content = system },
                new { role = "user", content = user }
            }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, _endpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var detail = responseBody.Length > 800 ? responseBody[..800] : responseBody;
            throw new HttpRequestException($"Translation service returned {(int)response.StatusCode}: {detail}");
        }

        using var document = JsonDocument.Parse(responseBody);
        var content = document.RootElement.GetProperty("choices")[0]
            .GetProperty("message").GetProperty("content").GetString();
        if (string.IsNullOrWhiteSpace(content))
            throw new InvalidDataException("Translation service returned an empty response.");
        using var translatedDocument = JsonDocument.Parse(content);
        if (!translatedDocument.RootElement.TryGetProperty("translations", out var translations) ||
            translations.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException("Translation response did not contain a translations array.");

        var result = translations.EnumerateArray().Select(x =>
            x.ValueKind == JsonValueKind.String ? x.GetString() ?? string.Empty : string.Empty).ToArray();
        if (result.Length != sourceTexts.Count || result.Any(string.IsNullOrWhiteSpace))
            throw new InvalidDataException("Translation response count does not match the input; no files were changed.");

        for (var i = 0; i < result.Length; i++)
        {
            var validation = LocalizationQualityValidator.Validate(sourceTexts[i], result[i]);
            if (!validation.CanApply)
                throw new InvalidDataException($"Unsafe translation at row {i + 1}: " +
                    string.Join("; ", validation.Issues.Where(x => x.Severity == LocalizationIssueSeverity.Error).Select(x => x.Message)));
        }

        return result;
    }
}
