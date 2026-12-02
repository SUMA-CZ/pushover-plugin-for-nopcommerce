using System.ComponentModel;
using System.Globalization;
using LinqToDB;
using Nop.Core.Domain.Logging;
using Nop.Data;
using Nop.Plugin.Misc.Pushover.Domain;
using Nop.Services.Configuration;
using Nop.Services.Logging;
using Nop.Services.ScheduleTasks;

namespace Nop.Plugin.Misc.Pushover.Services;

/// <summary>
/// The sender (SND-1): purges the history, reads the system log, applies the flood guard and sends the outbox
/// </summary>
public class SenderTask : IScheduleTask
{
    private readonly AlertQueue _alertQueue;
    private readonly AlertTexts _texts;
    private readonly ILogger _logger;
    private readonly IRepository<Log> _logRepository;
    private readonly IRepository<PushoverMessage> _messageRepository;
    private readonly ISettingService _settingService;
    private readonly PushoverClient _client;

    public SenderTask(AlertQueue alertQueue,
        AlertTexts texts,
        ILogger logger,
        IRepository<Log> logRepository,
        IRepository<PushoverMessage> messageRepository,
        ISettingService settingService,
        PushoverClient client)
    {
        _alertQueue = alertQueue;
        _texts = texts;
        _logger = logger;
        _logRepository = logRepository;
        _messageRepository = messageRepository;
        _settingService = settingService;
        _client = client;
    }

    public async Task ExecuteAsync()
    {
        try
        {
            await RunAsync();
        }
        catch (Exception exception)
        {
            // logged here with the plugin's prefix: nopCommerce's own "task failed" entry would become an alert (LOG-7)
            await _logger.ErrorAsync($"{PushoverDefaults.LogPrefix} The sender failed: {exception.Message}", exception);
        }
    }

    private async Task RunAsync()
    {
        var settings = await _settingService.LoadSettingAsync<PushoverSettings>();
        var nowUtc = DateTime.UtcNow;
        var changed = new List<string>();

        await PurgeHistoryAsync(settings, nowUtc);
        await ScanLogAsync(settings, nowUtc, changed);

        // the entries just queued must not be read again when something below fails
        await SaveStateAsync(settings, changed);

        if (!settings.IsActive())
            return;
        try
        {
            await SendQueuedAsync(settings, nowUtc, changed);
        }
        finally
        {
            await SaveStateAsync(settings, changed);
        }
    }

    private async Task SaveStateAsync(PushoverSettings settings, List<string> changed)
    {
        if (changed.Count == 0)
            return;

        // keys saved while the sender ran: what the old ones caused no longer holds
        var current = await _settingService.LoadSettingAsync<PushoverSettings>();
        if (current.AppToken != settings.AppToken)
            changed.RemoveAll(name => name == nameof(PushoverSettings.PausedUntilUtc));
        if (current.AppToken != settings.AppToken || current.UserKey != settings.UserKey)
            changed.RemoveAll(name => name == nameof(PushoverSettings.KeysRejected));

        // only the state the sender owns is written, so a configuration saved meanwhile is kept
        foreach (var name in changed.Distinct())
        {
            var property = typeof(PushoverSettings).GetProperty(name)!;
            var value = TypeDescriptor.GetConverter(property.PropertyType).ConvertToInvariantString(property.GetValue(settings)) ?? string.Empty;
            await _settingService.SetSettingAsync($"{nameof(PushoverSettings)}.{name}", value, 0, false);
        }
        changed.Clear();
        await _settingService.ClearCacheAsync();
    }

    #region History (HIS-2)

    private Task PurgeHistoryAsync(PushoverSettings settings, DateTime nowUtc)
    {
        var limit = nowUtc.AddDays(-Math.Max(settings.HistoryDays, 1));
        return _messageRepository.DeleteAsync(m => m.CreatedOnUtc < limit);
    }

    #endregion

    #region Log scan (LOG-1, LOG-8)

    private async Task ScanLogAsync(PushoverSettings settings, DateTime nowUtc, List<string> changed)
    {
        // nopCommerce publishes no event for a new log entry and ILogger cannot filter by id, so the table is read directly
        var scanUtc = DateTime.UtcNow;
        var maxId = await _logRepository.Table.MaxAsync(l => (int?)l.Id) ?? 0;
        var lastId = settings.LastLogId;

        var cutoff = nowUtc.AddMinutes(-PushoverDefaults.BacklogLimitMinutes);

        // the log was cleared and the ids started again, or only the newest entries were deleted: what was there at the
        // previous scan must not be read again
        if (maxId < lastId)
        {
            lastId = 0;
            var previousScan = new DateTime(settings.LastLogScanTicks, DateTimeKind.Utc);
            if (previousScan > cutoff)
                cutoff = previousScan;
        }

        var newLastId = maxId;
        if (settings.IsActive() && maxId > lastId)
        {
            var rows = await _logRepository.Table
                .Where(l => l.Id > lastId && l.Id <= maxId && l.CreatedOnUtc >= cutoff)
                .OrderBy(l => l.Id)
                .Take(PushoverDefaults.ScanBatchSize)
                .Select(l => new { l.Id, l.LogLevelId, l.ShortMessage, l.CreatedOnUtc })
                .ToListAsync();
            if (rows.Count == PushoverDefaults.ScanBatchSize)
                newLastId = rows[^1].Id;

            var entries = rows.Select(r => new LogEntry(r.Id, (LogLevel)r.LogLevelId, r.ShortMessage,
                DateTime.SpecifyKind(r.CreatedOnUtc, DateTimeKind.Utc)));
            var matches = LogRules.Select(entries, settings.GetLogRules(), settings.SkipNotFoundErrors, nowUtc);
            if (matches.Count > 0)
            {
                var store = await _texts.GetStoreAsync();
                var messages = new List<PushoverMessage>();
                foreach (var match in matches)
                {
                    var title = await _texts.GetAsync("LogAlert.Title", await _texts.GetEnumAsync(match.Entry.Level), store?.Name);
                    messages.Add(AlertQueue.Create(MessageKind.Log, title, match.Entry.ShortMessage,
                        AlertTexts.AdminUrl(store, $"Log/View/{match.Entry.Id}"), match.Rule.Priority, match.Rule.Sound, nowUtc));
                }
                await _alertQueue.QueueAsync(messages);
            }
        }

        if (newLastId != settings.LastLogId)
        {
            settings.LastLogId = newLastId;
            settings.LastLogScanTicks = scanUtc.Ticks;
            changed.Add(nameof(PushoverSettings.LastLogId));
            changed.Add(nameof(PushoverSettings.LastLogScanTicks));
        }
    }

    #endregion

    #region Sending (SND-2 to SND-8, FLD-1 to FLD-3)

    private async Task SendQueuedAsync(PushoverSettings settings, DateTime nowUtc, List<string> changed)
    {
        var queued = await _messageRepository.Table
            .Where(m => m.StatusId == (int)MessageStatus.Queued)
            .OrderBy(m => m.Id)
            .ToListAsync();
        if (queued.Count == 0)
            return;

        // wrong keys: no requests until they change, Pushover blocks an address that keeps sending refused ones (SND-8)
        if (settings.KeysRejected)
        {
            await FailAsync(queued, await _texts.GetAsync("Error.KeysRejected"));
            return;
        }

        // quota used up: no sending until Pushover's reset time (SND-4)
        if (settings.PausedUntilUtc.HasValue)
        {
            var pausedUntil = DateTime.SpecifyKind(settings.PausedUntilUtc.Value, DateTimeKind.Utc);
            if (pausedUntil > nowUtc)
            {
                await FailAsync(queued, await _texts.GetAsync("Error.QuotaPaused", FormatUtc(pausedUntil)));
                return;
            }

            settings.PausedUntilUtc = null;
            changed.Add(nameof(PushoverSettings.PausedUntilUtc));
        }

        // a summary still waiting is not an alert: it is never merged, suppressed or counted
        var summaries = queued.Where(m => m.Kind == MessageKind.Summary).ToList();
        var byId = queued.Where(m => m.Kind != MessageKind.Summary).ToDictionary(m => m.Id);
        var recentlySent = await GetRecentlySentAsync(settings, nowUtc);
        var decision = FloodGuard.Decide(
            byId.Values.Select(m => new GuardItem(m.Id, m.Title, m.Text, m.Priority, m.CreatedOnUtc, m.Count, m.Kind == MessageKind.Event)),
            recentlySent, settings.PushesPerRun);

        await SuppressAsync(decision.SuppressedAsRepeat.Select(id => byId[id]).ToList(), "Suppressed.Repeat");

        // merged rows live on as the count of the row that is sent (FLD-1)
        foreach (var send in decision.Send.Where(s => s.MergedIds.Count > 0))
        {
            byId[send.Id].Count = send.Count;
            byId[send.Id].Priority = send.Priority;
            await _messageRepository.UpdateAsync(byId[send.Id], false);
        }
        var merged = decision.Send.SelectMany(s => s.MergedIds).Select(id => byId[id]).ToList();
        if (merged.Count > 0)
            await _messageRepository.DeleteAsync(merged, false);

        var deadlineUtc = nowUtc.Add(PushoverDefaults.RunBudget);
        var failures = new List<string>();
        var answered = false;
        var stopped = false;
        string stopNote = null;

        // sends one message and saves what became of it at once, so that it is never sent again
        async Task SendAsync(PushoverMessage message)
        {
            var result = await _client.SendAsync(new PushoverRequest(settings.AppToken, settings.UserKey, message.Title,
                await MessageTextAsync(message), message.Url, message.Priority, message.Sound));

            ApplyResult(message, result, DateTime.UtcNow);
            await _messageRepository.UpdateAsync(message, false);
            UpdateQuota(settings, result, changed);
            if (result.Outcome != SendOutcome.Sent)
                failures.Add(result.Error);

            switch (result.Outcome)
            {
                case SendOutcome.RetryLater:
                    // the others would only wait for the same timeout (SND-3)
                    stopped = true;
                    break;

                case SendOutcome.KeysRejected:
                    stopped = true;
                    settings.KeysRejected = true;
                    changed.Add(nameof(PushoverSettings.KeysRejected));
                    stopNote = await _texts.GetAsync("Error.KeysRejected");
                    break;

                case SendOutcome.QuotaExceeded:
                    stopped = true;
                    var pausedUntil = result.QuotaResetUtc is { } reset && reset > nowUtc
                        ? reset
                        : nowUtc.AddHours(PushoverDefaults.QuotaPauseFallbackHours);
                    settings.PausedUntilUtc = pausedUntil;
                    changed.Add(nameof(PushoverSettings.PausedUntilUtc));
                    stopNote = await _texts.GetAsync("Error.QuotaPaused", FormatUtc(pausedUntil));
                    break;

                default:
                    answered = true;
                    break;
            }
        }

        // what is not sent in time stays queued for the next run (SND-7)
        bool MaySend() => !stopped && DateTime.UtcNow < deadlineUtc;

        foreach (var send in decision.Send)
        {
            if (!MaySend())
                break;
            await SendAsync(byId[send.Id]);
        }

        // the cap applies only while Pushover answers; during an outage the rest stays queued (FLD-3)
        if (answered && !stopped && decision.CapSuppressedCount > 0)
        {
            await AddToSummaryAsync(summaries, decision.CapSuppressedCount, decision.SummaryPriority, nowUtc);
            await SuppressAsync(decision.SuppressedByCap.Select(id => byId[id]).ToList(), "Suppressed.Cap");
        }

        foreach (var summary in summaries)
        {
            if (!MaySend())
                break;
            await SendAsync(summary);
        }

        // quota used up or wrong keys: the rest cannot be sent either
        if (stopNote != null)
            await FailAsync(byId.Values.Except(merged).Concat(summaries).Where(m => m.Status == MessageStatus.Queued).ToList(), stopNote);

        if (failures.Count > 0)
        {
            settings.LastError = failures[^1];
            settings.LastErrorOnUtc = DateTime.UtcNow;
            changed.Add(nameof(PushoverSettings.LastError));
            changed.Add(nameof(PushoverSettings.LastErrorOnUtc));

            // one entry per run at most; its prefix keeps it from becoming an alert (SND-5, LOG-7)
            var text = stopNote ?? failures[^1];
            await _logger.WarningAsync($"{PushoverDefaults.LogPrefix} {failures.Count} alert(s) could not be sent: {text}");
        }
    }

    /// <summary>
    /// Adds the number to the summary still waiting, or queues a new one (FLD-3)
    /// </summary>
    private async Task AddToSummaryAsync(List<PushoverMessage> summaries, int count, int priority, DateTime nowUtc)
    {
        var summary = summaries.FirstOrDefault();
        if (summary != null)
        {
            summary.Count += count;
            summary.Priority = Math.Max(summary.Priority, priority);
            summary.Text = await _texts.GetAsync("Summary.Text", summary.Count);
            await _messageRepository.UpdateAsync(summary, false);
            return;
        }

        var store = await _texts.GetStoreAsync();
        summary = AlertQueue.Create(MessageKind.Summary, store?.Name, await _texts.GetAsync("Summary.Text", count),
            AlertTexts.AdminUrl(store, "Pushover/Configure"), (AlertPriority)priority, null, nowUtc);
        summary.Count = count;
        await _alertQueue.QueueAsync(summary);
        summaries.Add(summary);
    }

    private async Task SuppressAsync(IList<PushoverMessage> messages, string reasonKey)
    {
        if (messages.Count == 0)
            return;

        var reason = await _texts.GetAsync(reasonKey);
        foreach (var message in messages)
            MarkSuppressed(message, reason);
        await _messageRepository.UpdateAsync(messages, false);
    }

    private async Task FailAsync(IList<PushoverMessage> messages, string error)
    {
        foreach (var message in messages)
            MarkFailed(message, error);
        await _messageRepository.UpdateAsync(messages, false);
    }

    private async Task<ISet<(string, string)>> GetRecentlySentAsync(PushoverSettings settings, DateTime nowUtc)
    {
        var set = new HashSet<(string, string)>();
        if (settings.RepeatWindowMinutes <= 0)
            return set;

        var since = nowUtc.AddMinutes(-settings.RepeatWindowMinutes);
        var sent = await _messageRepository.Table
            .Where(m => m.StatusId == (int)MessageStatus.Sent && m.KindId != (int)MessageKind.Event && m.SentOnUtc >= since)
            .Select(m => new { m.Title, m.Text })
            .ToListAsync();
        foreach (var m in sent)
            set.Add((m.Title ?? string.Empty, m.Text ?? string.Empty));
        return set;
    }

    private async Task<string> MessageTextAsync(PushoverMessage message)
    {
        if (message.Count <= 1 || message.Kind == MessageKind.Summary)
            return message.Text;

        // the text is shortened, so that the count is not cut off (FLD-1, SND-6)
        var countLength = (await _texts.GetAsync("Alert.WithCount", string.Empty, message.Count)).Length;
        var text = TextLimits.Cut(message.Text, Math.Max(PushoverDefaults.TextMaxLength - countLength, 0));
        return await _texts.GetAsync("Alert.WithCount", text, message.Count);
    }

    private static void UpdateQuota(PushoverSettings settings, SendResult result, List<string> changed)
    {
        if (result.QuotaRemaining.HasValue && result.QuotaRemaining != settings.QuotaRemaining)
        {
            settings.QuotaRemaining = result.QuotaRemaining;
            changed.Add(nameof(PushoverSettings.QuotaRemaining));
        }
        if (result.QuotaLimit.HasValue && result.QuotaLimit != settings.QuotaLimit)
        {
            settings.QuotaLimit = result.QuotaLimit;
            changed.Add(nameof(PushoverSettings.QuotaLimit));
        }
        if (result.QuotaResetUtc.HasValue && result.QuotaResetUtc != settings.QuotaResetUtc)
        {
            settings.QuotaResetUtc = result.QuotaResetUtc;
            changed.Add(nameof(PushoverSettings.QuotaResetUtc));
        }
    }

    /// <summary>
    /// What one Pushover answer does to the message (SND-2 to SND-4, SND-8)
    /// </summary>
    public static void ApplyResult(PushoverMessage message, SendResult result, DateTime nowUtc)
    {
        message.Attempts++;
        switch (result.Outcome)
        {
            case SendOutcome.Sent:
                message.Status = MessageStatus.Sent;
                message.SentOnUtc = nowUtc;
                message.Error = null;
                break;

            case SendOutcome.RetryLater:
                message.Error = Cut(result.Error);
                if (message.Attempts >= PushoverDefaults.MaxAttempts)
                    message.Status = MessageStatus.Failed;
                break;

            default:
                MarkFailed(message, result.Error);
                break;
        }
    }

    private static void MarkFailed(PushoverMessage message, string error)
    {
        message.Status = MessageStatus.Failed;
        message.Error = Cut(error);
    }

    private static void MarkSuppressed(PushoverMessage message, string reason)
    {
        message.Status = MessageStatus.Suppressed;
        message.Error = Cut(reason);
    }

    private static string Cut(string text) => TextLimits.Cut(text, 1000);

    private static string FormatUtc(DateTime utc) => utc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    #endregion
}
