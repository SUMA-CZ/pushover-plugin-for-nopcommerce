using System.Text.Json;
using System.Text.Json.Serialization;
using Nop.Core.Configuration;
using Nop.Plugin.Misc.Pushover.Domain;

namespace Nop.Plugin.Misc.Pushover;

/// <summary>
/// One set for the whole installation (store 0)
/// </summary>
public class PushoverSettings : ISettings
{
    #region Connection (SET-1)

    public string AppToken { get; set; }

    public string UserKey { get; set; }

    public bool Enabled { get; set; }

    #endregion

    #region Merchant-tunable

    public bool IncludeCustomerName { get; set; }

    public int PushesPerRun { get; set; }

    public int RepeatWindowMinutes { get; set; }

    public int HistoryDays { get; set; }

    public bool SkipNotFoundErrors { get; set; }

    /// <summary>
    /// List of <see cref="EventAlertConfig"/>
    /// </summary>
    public string EventAlertsJson { get; set; }

    /// <summary>
    /// Ordered list of <see cref="LogRule"/>
    /// </summary>
    public string LogRulesJson { get; set; }

    #endregion

    #region State, written by the sender

    public int LastLogId { get; set; }

    /// <summary>
    /// Time (UTC ticks) of the scan that set <see cref="LastLogId"/>. Ticks: a DateTime setting loses the fractions of a second
    /// </summary>
    public long LastLogScanTicks { get; set; }

    public string LastError { get; set; }

    public DateTime? LastErrorOnUtc { get; set; }

    public int? QuotaLimit { get; set; }

    public int? QuotaRemaining { get; set; }

    public DateTime? QuotaResetUtc { get; set; }

    /// <summary>
    /// Sending pauses until then after Pushover answered 429 (SND-4)
    /// </summary>
    public DateTime? PausedUntilUtc { get; set; }

    /// <summary>
    /// Pushover refused the token or the key; nothing is sent until they change or a test message succeeds (SND-8)
    /// </summary>
    public bool KeysRejected { get; set; }

    #endregion

    #region Helpers

    private static readonly JsonSerializerOptions _json = new() { Converters = { new JsonStringEnumConverter() } };

    /// <summary>
    /// True when alerts may be queued and sent (SET-3)
    /// </summary>
    public bool IsActive() => Enabled && !string.IsNullOrWhiteSpace(AppToken) && !string.IsNullOrWhiteSpace(UserKey);

    /// <summary>
    /// The seven event alerts; one missing from the stored list gets its installed default
    /// </summary>
    public IList<EventAlertConfig> GetEventAlerts()
    {
        var stored = Deserialize<EventAlertConfig>(EventAlertsJson);
        return PushoverDefaults.DefaultEventAlerts()
            .Select(d => stored.FirstOrDefault(s => s.Type == d.Type) ?? d)
            .ToList();
    }

    public void SetEventAlerts(IEnumerable<EventAlertConfig> alerts) => EventAlertsJson = JsonSerializer.Serialize(alerts, _json);

    public IList<LogRule> GetLogRules() => Deserialize<LogRule>(LogRulesJson);

    public void SetLogRules(IEnumerable<LogRule> rules) => LogRulesJson = JsonSerializer.Serialize(rules, _json);

    private static List<T> Deserialize<T>(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return [];
        try
        {
            return JsonSerializer.Deserialize<List<T>>(json, _json) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    #endregion
}
