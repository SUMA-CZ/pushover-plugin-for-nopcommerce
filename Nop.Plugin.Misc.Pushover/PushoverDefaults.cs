using Nop.Core.Domain.Logging;
using Nop.Plugin.Misc.Pushover.Domain;

namespace Nop.Plugin.Misc.Pushover;

/// <summary>
/// Every number of the spec (Q-4), the installed defaults and the presets, in one place
/// </summary>
public static class PushoverDefaults
{
    public const string SystemName = "Misc.Pushover";

    /// <summary>
    /// Start of every log entry the plugin writes; such entries never become alerts (LOG-7)
    /// </summary>
    public const string LogPrefix = "[Pushover]";

    /// <summary>
    /// Start of nopCommerce's log entry for a missing page (LOG-9)
    /// </summary>
    public const string NotFoundLogPrefix = "Error 404";

    public const string ResourcePrefix = "Plugins.Misc.Pushover.";

    #region Pushover API

    public const string ApiBaseUrl = "https://api.pushover.net/1/";
    public const string MessagesPath = "messages.json";
    public const string SoundsPath = "sounds.json";
    public static readonly TimeSpan HttpTimeout = TimeSpan.FromSeconds(15);

    /// <summary>
    /// The configuration page waits for the list of sounds this long at most (SET-5)
    /// </summary>
    public static readonly TimeSpan SoundsTimeout = TimeSpan.FromSeconds(3);

    // Pushover's limits, in characters (SND-6)
    public const int TitleMaxLength = 250;
    public const int TextMaxLength = 1024;
    public const int UrlMaxLength = 512;

    #endregion

    #region Sender

    public const string TaskName = "Pushover alerts";
    public const string TaskType = "Nop.Plugin.Misc.Pushover.Services.SenderTask";

    /// <summary>
    /// Period of the sender task (SND-1)
    /// </summary>
    public const int TaskPeriodSeconds = 60;

    /// <summary>
    /// No push is started later than this after the start of a run. With the HTTP timeout on top, a run still ends
    /// before the next one starts (SND-7)
    /// </summary>
    public static readonly TimeSpan RunBudget = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Attempts before a message that could not be delivered is marked failed (SND-3)
    /// </summary>
    public const int MaxAttempts = 5;

    /// <summary>
    /// Log entries older than this are never pushed (LOG-8)
    /// </summary>
    public const int BacklogLimitMinutes = 60;

    /// <summary>
    /// Log entries read in one run at most; the rest is read by the next runs
    /// </summary>
    public const int ScanBatchSize = 1000;

    /// <summary>
    /// Used when Pushover reports the quota is used up but not when it resets (SND-4)
    /// </summary>
    public const int QuotaPauseFallbackHours = 24;

    #endregion

    #region Installed values of the merchant-tunable settings

    public const int DefaultPushesPerRun = 10;          // FLD-3
    public const int DefaultRepeatWindowMinutes = 10;   // FLD-2
    public const int DefaultHistoryDays = 30;           // HIS-2

    // highest values the configuration page accepts
    public const int MaxPushesPerRun = 100;
    public const int MaxRepeatWindowMinutes = 10080;
    public const int MaxHistoryDays = 3650;

    #endregion

    /// <summary>
    /// The event alerts and their installed state (EVT-1)
    /// </summary>
    public static IList<EventAlertConfig> DefaultEventAlerts() =>
    [
        new() { Type = EventAlertType.OrderPlaced, Enabled = true, Priority = AlertPriority.Normal },
        new() { Type = EventAlertType.OrderPaid, Enabled = true, Priority = AlertPriority.Normal },
        new() { Type = EventAlertType.OrderCancelled, Enabled = true, Priority = AlertPriority.Normal },
        new() { Type = EventAlertType.OrderRefunded, Enabled = true, Priority = AlertPriority.Normal },
        new() { Type = EventAlertType.ShipmentSent, Enabled = false, Priority = AlertPriority.Normal },
        new() { Type = EventAlertType.ShipmentDelivered, Enabled = false, Priority = AlertPriority.Normal },
        new() { Type = EventAlertType.CustomerRegistered, Enabled = false, Priority = AlertPriority.Normal }
    ];

    /// <summary>
    /// The rule installed with the plugin (LOG-4)
    /// </summary>
    public static IList<LogRule> DefaultLogRules() =>
    [
        new() { Name = "Errors", MinLevel = LogLevel.Error, Priority = AlertPriority.High, Enabled = true }
    ];

    /// <summary>
    /// Known plugins and their log prefixes (LOG-5). Recognised by system name only
    /// </summary>
    public static readonly IReadOnlyList<LogRulePreset> Presets =
    [
        new("Payments.GoPay", "GoPay", "[GoPay]"),
        new("Suma.Shipping.Zaslat", "Zaslat", "[Zaslat]")
    ];
}
