using Nop.Core.Domain.Logging;

namespace Nop.Plugin.Misc.Pushover.Domain;

/// <summary>
/// Configuration of one event alert (EVT-1); stored as JSON in PushoverSettings.EventAlertsJson
/// </summary>
public class EventAlertConfig
{
    public EventAlertType Type { get; set; }

    public bool Enabled { get; set; }

    public AlertPriority Priority { get; set; }

    public string Sound { get; set; } = string.Empty;
}

/// <summary>
/// One log rule (LOG-2); stored as JSON in PushoverSettings.LogRulesJson
/// </summary>
public class LogRule
{
    public string Name { get; set; } = string.Empty;

    public LogLevel MinLevel { get; set; } = LogLevel.Error;

    /// <summary>
    /// Optional "message contains" text, compared without regard to case
    /// </summary>
    public string Contains { get; set; } = string.Empty;

    public AlertPriority Priority { get; set; } = AlertPriority.High;

    public string Sound { get; set; } = string.Empty;

    public bool Enabled { get; set; } = true;
}

/// <summary>
/// A ready-made rule for a known plugin (LOG-5)
/// </summary>
public record LogRulePreset(string PluginSystemName, string Name, string Prefix);
