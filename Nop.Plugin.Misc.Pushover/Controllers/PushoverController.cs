using LinqToDB;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Core.Domain.Logging;
using Nop.Data;
using Nop.Plugin.Misc.Pushover.Domain;
using Nop.Plugin.Misc.Pushover.Models;
using Nop.Plugin.Misc.Pushover.Services;
using Nop.Services.Configuration;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Plugins;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Models.Extensions;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Misc.Pushover.Controllers;

[Area(AreaNames.ADMIN)]
[AuthorizeAdmin]
[AutoValidateAntiforgeryToken]
public class PushoverController : BasePluginController
{
    private const string ViewPath = "~/Plugins/Misc.Pushover/Views/Configure.cshtml";

    /// <summary>
    /// Length of the Value column of the Setting table
    /// </summary>
    private const int SettingValueMaxLength = 6000;

    private static readonly AlertPriority[] _eventPriorities = [AlertPriority.Lowest, AlertPriority.Low, AlertPriority.Normal, AlertPriority.High];
    private static readonly AlertPriority[] _rulePriorities = [AlertPriority.DoNotSend, .. _eventPriorities];

    private readonly AlertTexts _texts;
    private readonly IDateTimeHelper _dateTimeHelper;
    private readonly ILocalizationService _localizationService;
    private readonly INotificationService _notificationService;
    private readonly IPluginService _pluginService;
    private readonly IRepository<PushoverMessage> _messageRepository;
    private readonly ISettingService _settingService;
    private readonly PushoverClient _client;

    public PushoverController(AlertTexts texts,
        IDateTimeHelper dateTimeHelper,
        ILocalizationService localizationService,
        INotificationService notificationService,
        IPluginService pluginService,
        IRepository<PushoverMessage> messageRepository,
        ISettingService settingService,
        PushoverClient client)
    {
        _texts = texts;
        _dateTimeHelper = dateTimeHelper;
        _localizationService = localizationService;
        _notificationService = notificationService;
        _pluginService = pluginService;
        _messageRepository = messageRepository;
        _settingService = settingService;
        _client = client;
    }

    #region Configuration

    [CheckPermission(StandardPermission.Configuration.MANAGE_PLUGINS)]
    public async Task<IActionResult> Configure()
    {
        var settings = await _settingService.LoadSettingAsync<PushoverSettings>();
        var model = new ConfigurationModel
        {
            AppToken = settings.AppToken,
            UserKey = settings.UserKey,
            Enabled = settings.Enabled,
            IncludeCustomerName = settings.IncludeCustomerName,
            PushesPerRun = settings.PushesPerRun,
            RepeatWindowMinutes = settings.RepeatWindowMinutes,
            HistoryDays = settings.HistoryDays,
            SkipNotFoundErrors = settings.SkipNotFoundErrors,
            EventAlerts = settings.GetEventAlerts().Select(a => new EventAlertModel
            {
                Type = (int)a.Type,
                Enabled = a.Enabled,
                Priority = (int)a.Priority,
                Sound = a.Sound
            }).ToList(),
            LogRules = settings.GetLogRules().Select(r => new LogRuleModel
            {
                Name = r.Name,
                MinLevel = (int)r.MinLevel,
                Contains = r.Contains,
                Priority = (int)r.Priority,
                Sound = r.Sound,
                Enabled = r.Enabled
            }).ToList()
        };

        await PrepareModelAsync(model, settings, model.AppToken);
        return View(ViewPath, model);
    }

    [HttpPost, ActionName("Configure"), FormValueRequired("save")]
    [CheckPermission(StandardPermission.Configuration.MANAGE_PLUGINS)]
    public async Task<IActionResult> Save(ConfigurationModel model)
    {
        var settings = await _settingService.LoadSettingAsync<PushoverSettings>();

        await ValidateRangeAsync(nameof(model.PushesPerRun), model.PushesPerRun, 1, PushoverDefaults.MaxPushesPerRun);
        await ValidateRangeAsync(nameof(model.RepeatWindowMinutes), model.RepeatWindowMinutes, 0, PushoverDefaults.MaxRepeatWindowMinutes);
        await ValidateRangeAsync(nameof(model.HistoryDays), model.HistoryDays, 1, PushoverDefaults.MaxHistoryDays);

        // the repeat check reads the history, so it cannot look further back than that (FLD-2)
        if (model.HistoryDays is >= 1 and <= PushoverDefaults.MaxHistoryDays && model.RepeatWindowMinutes > model.HistoryDays * 24 * 60)
            ModelState.AddModelError(nameof(model.RepeatWindowMinutes), await _localizationService.GetResourceAsync("Plugins.Misc.Pushover.Fields.RepeatWindowMinutes.OverHistory"));

        model.LogRules ??= [];
        model.EventAlerts ??= [];
        if (model.LogRules.Any(r => string.IsNullOrWhiteSpace(r.Name)))
            ModelState.AddModelError(string.Empty, await _localizationService.GetResourceAsync("Plugins.Misc.Pushover.LogRules.NameRequired"));

        var probe = new PushoverSettings();
        probe.SetLogRules(ToLogRules(model.LogRules));
        probe.SetEventAlerts(ToEventAlerts(model.EventAlerts));
        if (probe.LogRulesJson.Length > SettingValueMaxLength || probe.EventAlertsJson.Length > SettingValueMaxLength)
            ModelState.AddModelError(string.Empty, await _localizationService.GetResourceAsync("Plugins.Misc.Pushover.LogRules.TooLong"));

        if (!ModelState.IsValid)
        {
            await PrepareModelAsync(model, settings, model.AppToken);
            return View(ViewPath, model);
        }

        var appToken = model.AppToken?.Trim();
        var userKey = model.UserKey?.Trim();
        var tokenChanged = !SameKey(settings.AppToken, appToken);
        var keysChanged = tokenChanged || !SameKey(settings.UserKey, userKey);

        settings.AppToken = appToken;
        settings.UserKey = userKey;
        settings.Enabled = model.Enabled;
        settings.IncludeCustomerName = model.IncludeCustomerName;
        settings.PushesPerRun = model.PushesPerRun;
        settings.RepeatWindowMinutes = model.RepeatWindowMinutes;
        settings.HistoryDays = model.HistoryDays;
        settings.SkipNotFoundErrors = model.SkipNotFoundErrors;
        settings.EventAlertsJson = probe.EventAlertsJson;
        settings.LogRulesJson = probe.LogRulesJson;

        // only the configuration is written; the state belongs to the sender, except what the old keys caused
        await _settingService.SaveSettingAsync(settings, s => s.AppToken, clearCache: false);
        await _settingService.SaveSettingAsync(settings, s => s.UserKey, clearCache: false);
        await _settingService.SaveSettingAsync(settings, s => s.Enabled, clearCache: false);
        await _settingService.SaveSettingAsync(settings, s => s.IncludeCustomerName, clearCache: false);
        await _settingService.SaveSettingAsync(settings, s => s.PushesPerRun, clearCache: false);
        await _settingService.SaveSettingAsync(settings, s => s.RepeatWindowMinutes, clearCache: false);
        await _settingService.SaveSettingAsync(settings, s => s.HistoryDays, clearCache: false);
        await _settingService.SaveSettingAsync(settings, s => s.SkipNotFoundErrors, clearCache: false);
        await _settingService.SaveSettingAsync(settings, s => s.EventAlertsJson, clearCache: false);
        await _settingService.SaveSettingAsync(settings, s => s.LogRulesJson, clearCache: false);
        await ResumeAsync(settings, tokenChanged, keysChanged);
        await _settingService.ClearCacheAsync();

        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Plugins.Saved"));
        return RedirectToAction("Configure");
    }

    /// <summary>
    /// SET-2: sends at once with the values in the form, not through the outbox; nothing is saved
    /// </summary>
    [HttpPost]
    [CheckPermission(StandardPermission.Configuration.MANAGE_PLUGINS)]
    public async Task<IActionResult> SendTest(TestModel model)
    {
        if (string.IsNullOrWhiteSpace(model.AppToken) || string.IsNullOrWhiteSpace(model.UserKey))
            return Json(new { success = false, message = await _localizationService.GetResourceAsync("Plugins.Misc.Pushover.Test.MissingKeys") });

        var settings = await _settingService.LoadSettingAsync<PushoverSettings>();
        var store = await _texts.GetStoreAsync();
        var message = AlertQueue.Create(MessageKind.Test, store?.Name,
            await _texts.GetAsync("Test.Text", store?.Name), AlertTexts.AdminUrl(store, "Pushover/Configure"),
            AlertPriority.Normal, null, DateTime.UtcNow);

        var result = await _client.SendAsync(new PushoverRequest(model.AppToken.Trim(), model.UserKey.Trim(), message.Title, message.Text, message.Url));
        SenderTask.ApplyResult(message, result, DateTime.UtcNow);
        if (message.Status == MessageStatus.Queued)
            message.Status = MessageStatus.Failed;
        await _messageRepository.InsertAsync(message, false);

        // the saved keys work: the sender may go on
        if (result.Outcome == SendOutcome.Sent)
        {
            var sameToken = SameKey(settings.AppToken, model.AppToken);
            if (await ResumeAsync(settings, sameToken, sameToken && SameKey(settings.UserKey, model.UserKey)))
                await _settingService.ClearCacheAsync();
        }

        if (result.QuotaRemaining.HasValue)
        {
            settings.QuotaRemaining = result.QuotaRemaining;
            settings.QuotaLimit = result.QuotaLimit;
            settings.QuotaResetUtc = result.QuotaResetUtc;
            await _settingService.SaveSettingAsync(settings, s => s.QuotaRemaining, clearCache: false);
            await _settingService.SaveSettingAsync(settings, s => s.QuotaLimit, clearCache: false);
            await _settingService.SaveSettingAsync(settings, s => s.QuotaResetUtc, clearCache: false);
            await _settingService.ClearCacheAsync();
        }

        return result.Outcome == SendOutcome.Sent
            ? Json(new { success = true, message = await _localizationService.GetResourceAsync("Plugins.Misc.Pushover.Test.Sent") })
            : Json(new { success = false, message = string.Format(await _localizationService.GetResourceAsync("Plugins.Misc.Pushover.Test.Failed"), result.Error) });
    }

    #endregion

    #region History (HIS-1)

    [HttpPost]
    [CheckPermission(StandardPermission.Configuration.MANAGE_PLUGINS)]
    public async Task<IActionResult> History(HistorySearchModel searchModel)
    {
        var page = await _messageRepository.GetAllPagedAsync(query =>
        {
            if (searchModel.SearchStatusId >= 0)
                query = query.Where(m => m.StatusId == searchModel.SearchStatusId);
            return query.OrderByDescending(m => m.Id);
        }, searchModel.Page - 1, searchModel.PageSize);

        var model = await new HistoryListModel().PrepareToGridAsync(searchModel, page, () => page.SelectAwait(async m => new HistoryModel
        {
            Id = m.Id,
            CreatedOn = await UserTimeAsync(m.CreatedOnUtc),
            Kind = await _localizationService.GetLocalizedEnumAsync(m.Kind),
            Title = m.Title,
            Text = m.Text,
            Url = m.Url,
            PriorityId = m.Priority,
            Priority = await _localizationService.GetLocalizedEnumAsync((AlertPriority)m.Priority),
            StatusId = m.StatusId,
            Status = await _localizationService.GetLocalizedEnumAsync(m.Status),
            Attempts = m.Attempts,
            Count = m.Kind == MessageKind.Summary ? 1 : m.Count, // a summary's text gives its number
            Error = m.Error
        }));

        return Json(model);
    }

    #endregion

    #region Utilities

    private static bool SameKey(string a, string b) => (a?.Trim() ?? string.Empty) == (b?.Trim() ?? string.Empty);

    /// <summary>
    /// Ends the quota pause (SND-4) and the stop after refused keys (SND-8). The cache is left to the caller
    /// </summary>
    /// <returns>True when something was saved</returns>
    private async Task<bool> ResumeAsync(PushoverSettings settings, bool endPause, bool endRejection)
    {
        var saved = false;
        if (endPause && settings.PausedUntilUtc.HasValue)
        {
            settings.PausedUntilUtc = null;
            await _settingService.SaveSettingAsync(settings, s => s.PausedUntilUtc, clearCache: false);
            saved = true;
        }
        if (endRejection && settings.KeysRejected)
        {
            settings.KeysRejected = false;
            await _settingService.SaveSettingAsync(settings, s => s.KeysRejected, clearCache: false);
            saved = true;
        }
        return saved;
    }

    private async Task ValidateRangeAsync(string field, int value, int min, int max)
    {
        if (value < min || value > max)
            ModelState.AddModelError(field, string.Format(await _localizationService.GetResourceAsync("Plugins.Misc.Pushover.Fields.Range"), min, max));
    }

    private static IList<LogRule> ToLogRules(IEnumerable<LogRuleModel> rules) => rules.Select(r => new LogRule
    {
        Name = r.Name?.Trim() ?? string.Empty,
        MinLevel = Enum.IsDefined(typeof(LogLevel), r.MinLevel) ? (LogLevel)r.MinLevel : LogLevel.Error,
        Contains = r.Contains?.Trim() ?? string.Empty,
        Priority = _rulePriorities.Contains((AlertPriority)r.Priority) ? (AlertPriority)r.Priority : AlertPriority.Normal,
        Sound = r.Sound ?? string.Empty,
        Enabled = r.Enabled
    }).ToList();

    private static IList<EventAlertConfig> ToEventAlerts(IEnumerable<EventAlertModel> alerts)
    {
        var posted = alerts.ToList();
        return PushoverDefaults.DefaultEventAlerts().Select(d =>
        {
            var a = posted.FirstOrDefault(p => p.Type == (int)d.Type);
            return a == null ? d : new EventAlertConfig
            {
                Type = d.Type,
                Enabled = a.Enabled,
                Priority = _eventPriorities.Contains((AlertPriority)a.Priority) ? (AlertPriority)a.Priority : AlertPriority.Normal,
                Sound = a.Sound ?? string.Empty
            };
        }).ToList();
    }

    private async Task PrepareModelAsync(ConfigurationModel model, PushoverSettings settings, string token)
    {
        // state, shown only (SET-4)
        var now = DateTime.UtcNow;
        var status = model.Status;
        status.State = !settings.Enabled ? PluginState.Off
            : !settings.IsActive() ? PluginState.MissingKeys
            : settings.KeysRejected ? PluginState.KeysRejected
            : settings.PausedUntilUtc.HasValue && DateTime.SpecifyKind(settings.PausedUntilUtc.Value, DateTimeKind.Utc) > now ? PluginState.Paused
            : PluginState.Active;
        status.PausedUntil = await UserTimeAsync(settings.PausedUntilUtc);
        status.QuotaRemaining = settings.QuotaRemaining;
        status.QuotaLimit = settings.QuotaLimit;
        status.QuotaReset = await UserTimeAsync(settings.QuotaResetUtc);
        status.LastError = settings.LastError;
        status.LastErrorOn = await UserTimeAsync(settings.LastErrorOnUtc);

        var since = now.AddHours(-24);
        var counts = await _messageRepository.Table
            .Where(m => m.CreatedOnUtc >= since)
            .GroupBy(m => m.StatusId)
            .Select(g => new { StatusId = g.Key, Count = g.Count() })
            .ToListAsync();
        int Count(MessageStatus s) => counts.FirstOrDefault(c => c.StatusId == (int)s)?.Count ?? 0;
        status.Sent = Count(MessageStatus.Sent);
        status.Failed = Count(MessageStatus.Failed);
        status.Suppressed = Count(MessageStatus.Suppressed);
        status.Queued = Count(MessageStatus.Queued);

        model.AvailableStatuses = [new SelectListItem(await _localizationService.GetResourceAsync("Plugins.Misc.Pushover.History.AllStatuses"), "-1")];
        foreach (var s in Enum.GetValues<MessageStatus>())
            model.AvailableStatuses.Add(new SelectListItem(await _localizationService.GetLocalizedEnumAsync(s), ((int)s).ToString()));

        // event alert names, in the fixed order
        var posted = model.EventAlerts;
        model.EventAlerts = [];
        foreach (var alert in ToEventAlerts(posted))
        {
            model.EventAlerts.Add(new EventAlertModel
            {
                Type = (int)alert.Type,
                Name = await _localizationService.GetLocalizedEnumAsync(alert.Type),
                Enabled = alert.Enabled,
                Priority = (int)alert.Priority,
                Sound = alert.Sound
            });
        }

        // sounds (SET-5): read from Pushover; when that fails, the saved choices are kept as they are
        model.AvailableSounds = [new SelectListItem(await _localizationService.GetResourceAsync("Plugins.Misc.Pushover.Sound.Default"), string.Empty)];
        var sounds = await _client.GetSoundsAsync(token);
        if (sounds.Error != null && !string.IsNullOrWhiteSpace(token))
            model.SoundsError = string.Format(await _localizationService.GetResourceAsync("Plugins.Misc.Pushover.Sound.ListUnavailable"), sounds.Error);
        foreach (var (name, label) in sounds.Sounds)
            model.AvailableSounds.Add(new SelectListItem(label, name));
        foreach (var saved in model.EventAlerts.Select(a => a.Sound).Concat(model.LogRules.Select(r => r.Sound)))
        {
            if (!string.IsNullOrEmpty(saved) && model.AvailableSounds.All(s => s.Value != saved))
                model.AvailableSounds.Add(new SelectListItem(saved, saved));
        }

        model.AvailableEventPriorities = [];
        foreach (var p in _eventPriorities)
            model.AvailableEventPriorities.Add(new SelectListItem(await _localizationService.GetLocalizedEnumAsync(p), ((int)p).ToString()));
        model.AvailableRulePriorities = [];
        foreach (var p in _rulePriorities)
            model.AvailableRulePriorities.Add(new SelectListItem(await _localizationService.GetLocalizedEnumAsync(p), ((int)p).ToString()));
        model.AvailableLevels = [];
        foreach (var level in Enum.GetValues<LogLevel>())
            model.AvailableLevels.Add(new SelectListItem(await _localizationService.GetLocalizedEnumAsync(level), ((int)level).ToString()));

        // presets for the known plugins that are installed (LOG-5)
        model.AvailablePresets = [];
        foreach (var preset in PushoverDefaults.Presets)
        {
            if (await _pluginService.GetPluginDescriptorBySystemNameAsync<IPlugin>(preset.PluginSystemName) != null)
                model.AvailablePresets.Add(new PresetModel(
                    string.Format(await _localizationService.GetResourceAsync("Plugins.Misc.Pushover.LogRules.AddPreset"), preset.Name),
                    preset.Name, preset.Prefix));
        }

        model.History.SetGridPageSize();
    }

    private async Task<string> UserTimeAsync(DateTime? utc) =>
        utc.HasValue
            ? (await _dateTimeHelper.ConvertToUserTimeAsync(DateTime.SpecifyKind(utc.Value, DateTimeKind.Utc), DateTimeKind.Utc)).ToString("g")
            : string.Empty;

    #endregion
}
