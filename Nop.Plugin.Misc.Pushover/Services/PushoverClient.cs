using System.Globalization;
using System.Net;
using System.Text.Json;

namespace Nop.Plugin.Misc.Pushover.Services;

public enum SendOutcome
{
    Sent,

    /// <summary>
    /// Pushover refused the message (4xx other than 429); do not repeat it (SND-2)
    /// </summary>
    Rejected,

    /// <summary>
    /// Pushover refused the application token or the user key; every other message would be refused too (SND-8)
    /// </summary>
    KeysRejected,

    /// <summary>
    /// No answer, a server error or an answer that is not Pushover's; may be repeated (SND-3)
    /// </summary>
    RetryLater,

    /// <summary>
    /// Monthly quota used up, HTTP 429 (SND-4)
    /// </summary>
    QuotaExceeded
}

public record PushoverRequest(string Token, string User, string Title, string Message, string Url = null,
    int Priority = 0, string Sound = null);

public record SendResult(SendOutcome Outcome, string Error = null, int? QuotaLimit = null, int? QuotaRemaining = null,
    DateTime? QuotaResetUtc = null);

public record SoundsResult(IReadOnlyDictionary<string, string> Sounds, string Error);

/// <summary>
/// Pushover Message API: send a message, list sounds. Never throws for network or API errors
/// </summary>
public class PushoverClient
{
    private readonly HttpClient _httpClient;

    public PushoverClient(HttpClient httpClient)
    {
        httpClient.BaseAddress ??= new Uri(PushoverDefaults.ApiBaseUrl);
        httpClient.Timeout = PushoverDefaults.HttpTimeout;
        _httpClient = httpClient;
    }

    public async Task<SendResult> SendAsync(PushoverRequest request, CancellationToken cancellationToken = default)
    {
        var fields = new List<KeyValuePair<string, string>>
        {
            new("token", request.Token?.Trim() ?? string.Empty),
            new("user", request.User?.Trim() ?? string.Empty),
            new("message", MessageText(request))
        };
        var title = TextLimits.Cut(request.Title, PushoverDefaults.TitleMaxLength);
        if (!string.IsNullOrEmpty(title))
            fields.Add(new("title", title));
        var url = TextLimits.CutUrl(request.Url);
        if (!string.IsNullOrEmpty(url))
            fields.Add(new("url", url));
        if (request.Priority != 0)
            fields.Add(new("priority", request.Priority.ToString(CultureInfo.InvariantCulture)));
        if (!string.IsNullOrEmpty(request.Sound))
            fields.Add(new("sound", request.Sound));

        HttpResponseMessage response;
        try
        {
            response = await _httpClient.PostAsync(PushoverDefaults.MessagesPath, new FormUrlEncodedContent(fields), cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return new SendResult(SendOutcome.RetryLater, Hide(exception is TaskCanceledException ? "Pushover did not answer in time" : exception.Message, request));
        }

        using (response)
        {
            var body = await ReadBodyAsync(response, cancellationToken);
            var (limit, remaining, reset) = ReadQuota(response);
            var status = (int)response.StatusCode;

            var answer = ReadAnswer(body);

            // the status code is not enough: a proxy may answer 200 with a page of its own
            if (response.IsSuccessStatusCode && answer.Status == 1)
                return new SendResult(SendOutcome.Sent, null, limit, remaining, reset);
            if (response.IsSuccessStatusCode && answer.Status == null)
                return new SendResult(SendOutcome.RetryLater, $"HTTP {status}, but not an answer of Pushover", limit, remaining, reset);

            var error = Hide(ErrorText(body, response.StatusCode), request);
            var outcome = response.StatusCode == HttpStatusCode.TooManyRequests ? SendOutcome.QuotaExceeded
                : !response.IsSuccessStatusCode && status is < 400 or >= 500 ? SendOutcome.RetryLater
                : answer.KeysInvalid ? SendOutcome.KeysRejected
                : SendOutcome.Rejected;
            return new SendResult(outcome, error, limit, remaining, reset);
        }
    }

    public async Task<SoundsResult> GetSoundsAsync(string token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
            return new SoundsResult(new Dictionary<string, string>(), "No application token");

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(PushoverDefaults.SoundsTimeout);
        try
        {
            using var response = await _httpClient.GetAsync($"{PushoverDefaults.SoundsPath}?token={Uri.EscapeDataString(token.Trim())}", timeout.Token);
            var body = await ReadBodyAsync(response, timeout.Token);
            if (!response.IsSuccessStatusCode)
                return new SoundsResult(new Dictionary<string, string>(), ErrorText(body, response.StatusCode).Replace(token.Trim(), "***"));

            using var json = JsonDocument.Parse(body);
            var sounds = new Dictionary<string, string>();
            if (json.RootElement.ValueKind != JsonValueKind.Object)
                return new SoundsResult(sounds, $"HTTP {(int)response.StatusCode}, but not an answer of Pushover");
            if (json.RootElement.TryGetProperty("sounds", out var list) && list.ValueKind == JsonValueKind.Object)
            {
                foreach (var sound in list.EnumerateObject())
                    sounds[sound.Name] = sound.Value.ValueKind == JsonValueKind.String ? sound.Value.GetString() : sound.Name;
            }
            return new SoundsResult(sounds, null);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException && !cancellationToken.IsCancellationRequested)
        {
            var error = exception is TaskCanceledException ? "Pushover did not answer in time" : exception.Message;
            return new SoundsResult(new Dictionary<string, string>(), error.Replace(token.Trim(), "***"));
        }
    }

    /// <summary>
    /// Pushover requires a message; an empty one is replaced by the title
    /// </summary>
    private static string MessageText(PushoverRequest request)
    {
        var text = string.IsNullOrWhiteSpace(request.Message) ? request.Title : request.Message;
        return TextLimits.Cut(string.IsNullOrWhiteSpace(text) ? "-" : text, PushoverDefaults.TextMaxLength);
    }

    private static async Task<string> ReadBodyAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            return await response.Content.ReadAsStringAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return string.Empty;
        }
    }

    /// <summary>
    /// "status" of Pushover's answer, null when the body is not one, and whether the token or the user is marked invalid
    /// </summary>
    private static (int? Status, bool KeysInvalid) ReadAnswer(string body)
    {
        try
        {
            using var json = JsonDocument.Parse(body);
            var root = json.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return (null, false);

            bool Invalid(string name) => root.TryGetProperty(name, out var value)
                && value.ValueKind == JsonValueKind.String && value.GetString() == "invalid";

            int? status = root.TryGetProperty("status", out var s) && s.ValueKind == JsonValueKind.Number && s.TryGetInt32(out var number) ? number : null;
            return (status, Invalid("token") || Invalid("user"));
        }
        catch (JsonException)
        {
            return (null, false);
        }
    }

    /// <summary>
    /// Pushover's own error text: the "errors" array of the answer, or the HTTP status when there is none
    /// </summary>
    internal static string ErrorText(string body, HttpStatusCode statusCode)
    {
        try
        {
            using var json = JsonDocument.Parse(body);
            if (json.RootElement.ValueKind == JsonValueKind.Object
                && json.RootElement.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Array)
            {
                var texts = errors.EnumerateArray()
                    .Select(e => e.ValueKind == JsonValueKind.String ? e.GetString() : e.ToString())
                    .Where(t => !string.IsNullOrWhiteSpace(t))
                    .ToList();
                if (texts.Count > 0)
                    return string.Join("; ", texts);
            }
        }
        catch (JsonException)
        {
            // not JSON: fall back to the status
        }

        return $"HTTP {(int)statusCode} {statusCode}";
    }

    private static (int? limit, int? remaining, DateTime? reset) ReadQuota(HttpResponseMessage response)
    {
        static long? Header(HttpResponseMessage r, string name) =>
            r.Headers.TryGetValues(name, out var values)
            && long.TryParse(values.FirstOrDefault(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : null;

        var limit = Header(response, "X-Limit-App-Limit");
        var remaining = Header(response, "X-Limit-App-Remaining");
        var reset = Header(response, "X-Limit-App-Reset");
        return ((int?)limit, (int?)remaining, reset.HasValue ? DateTimeOffset.FromUnixTimeSeconds(reset.Value).UtcDateTime : null);
    }

    /// <summary>
    /// Keys are never written to the log or the history (SET-1)
    /// </summary>
    private static string Hide(string text, PushoverRequest request)
    {
        if (string.IsNullOrEmpty(text))
            return text;
        foreach (var secret in new[] { request.Token?.Trim(), request.User?.Trim() })
        {
            if (!string.IsNullOrEmpty(secret))
                text = text.Replace(secret, "***");
        }
        return text;
    }
}
