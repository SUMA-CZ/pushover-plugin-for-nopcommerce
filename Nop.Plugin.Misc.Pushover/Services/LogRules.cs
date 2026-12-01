using Nop.Core.Domain.Logging;
using Nop.Plugin.Misc.Pushover.Domain;

namespace Nop.Plugin.Misc.Pushover.Services;

/// <summary>
/// A system-log entry as the scan sees it
/// </summary>
public record LogEntry(int Id, LogLevel Level, string ShortMessage, DateTime CreatedOnUtc);

/// <summary>
/// A log entry that is to be pushed, with the rule that decided it
/// </summary>
public record LogMatch(LogEntry Entry, LogRule Rule);

/// <summary>
/// Matching of log entries against the rules (LOG-2 to LOG-9). Pure: no database, no HTTP
/// </summary>
public static class LogRules
{
    /// <summary>
    /// The first enabled rule that matches the entry, or null (LOG-2)
    /// </summary>
    public static LogRule FirstMatch(IEnumerable<LogRule> rules, LogLevel level, string message)
    {
        message ??= string.Empty;
        return rules.FirstOrDefault(rule => rule.Enabled
            && level >= rule.MinLevel
            && (string.IsNullOrEmpty(rule.Contains) || message.Contains(rule.Contains, StringComparison.OrdinalIgnoreCase)));
    }

    /// <summary>
    /// The plugin's own entries never become alerts (LOG-7)
    /// </summary>
    public static bool IsOwnEntry(string message) =>
        message?.StartsWith(PushoverDefaults.LogPrefix, StringComparison.Ordinal) == true;

    /// <summary>
    /// nopCommerce's "page not found" entry (LOG-9)
    /// </summary>
    public static bool IsNotFoundEntry(string message) =>
        message?.StartsWith(PushoverDefaults.NotFoundLogPrefix, StringComparison.Ordinal) == true;

    /// <summary>
    /// Entries that are to be pushed, in the order of the log
    /// </summary>
    /// <param name="entries">Entries added since the previous run</param>
    /// <param name="rules">Ordered rules</param>
    /// <param name="skipNotFound">LOG-9 checkbox</param>
    /// <param name="nowUtc">Current time; entries older than the backlog limit are skipped (LOG-8)</param>
    public static IList<LogMatch> Select(IEnumerable<LogEntry> entries, IList<LogRule> rules, bool skipNotFound, DateTime nowUtc)
    {
        var cutoff = nowUtc.AddMinutes(-PushoverDefaults.BacklogLimitMinutes);
        var matches = new List<LogMatch>();

        foreach (var entry in entries.OrderBy(e => e.Id))
        {
            if (entry.CreatedOnUtc < cutoff || IsOwnEntry(entry.ShortMessage))
                continue;
            if (skipNotFound && IsNotFoundEntry(entry.ShortMessage))
                continue;

            var rule = FirstMatch(rules, entry.Level, entry.ShortMessage);
            if (rule == null || rule.Priority == AlertPriority.DoNotSend)
                continue;

            matches.Add(new LogMatch(entry, rule));
        }

        return matches;
    }
}
