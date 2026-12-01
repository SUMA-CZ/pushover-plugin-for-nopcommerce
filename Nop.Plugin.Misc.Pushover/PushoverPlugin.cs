using Nop.Core.Domain.ScheduleTasks;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Plugins;
using Nop.Services.ScheduleTasks;

namespace Nop.Plugin.Misc.Pushover;

public class PushoverPlugin : BasePlugin, IMiscPlugin
{
    private readonly ILocalizationService _localizationService;
    private readonly IScheduleTaskService _scheduleTaskService;
    private readonly ISettingService _settingService;
    private readonly IWebHelper _webHelper;

    public PushoverPlugin(ILocalizationService localizationService,
        IScheduleTaskService scheduleTaskService,
        ISettingService settingService,
        IWebHelper webHelper)
    {
        _localizationService = localizationService;
        _scheduleTaskService = scheduleTaskService;
        _settingService = settingService;
        _webHelper = webHelper;
    }

    public override string GetConfigurationPageUrl() => $"{_webHelper.GetStoreLocation()}Admin/Pushover/Configure";

    /// <summary>
    /// INS-1: the table comes from the installation migration; here the settings, the rule, the task and the texts
    /// </summary>
    public override async Task InstallAsync()
    {
        var settings = new PushoverSettings
        {
            Enabled = true,
            PushesPerRun = PushoverDefaults.DefaultPushesPerRun,
            RepeatWindowMinutes = PushoverDefaults.DefaultRepeatWindowMinutes,
            HistoryDays = PushoverDefaults.DefaultHistoryDays,
            SkipNotFoundErrors = true
        };
        settings.SetEventAlerts(PushoverDefaults.DefaultEventAlerts());
        settings.SetLogRules(PushoverDefaults.DefaultLogRules());
        await _settingService.SaveSettingAsync(settings);

        if (await _scheduleTaskService.GetTaskByTypeAsync(PushoverDefaults.TaskType) == null)
        {
            await _scheduleTaskService.InsertTaskAsync(new ScheduleTask
            {
                Name = PushoverDefaults.TaskName,
                Type = PushoverDefaults.TaskType,
                Seconds = PushoverDefaults.TaskPeriodSeconds,
                Enabled = true,
                LastEnabledUtc = DateTime.UtcNow,
                StopOnError = false
            });
        }

        await _localizationService.AddOrUpdateLocaleResourceAsync(PushoverResources.English);

        await base.InstallAsync();
    }

    public override async Task UninstallAsync()
    {
        await _settingService.DeleteSettingAsync<PushoverSettings>();

        var task = await _scheduleTaskService.GetTaskByTypeAsync(PushoverDefaults.TaskType);
        if (task != null)
            await _scheduleTaskService.DeleteTaskAsync(task);

        await _localizationService.DeleteLocaleResourcesAsync(PushoverDefaults.ResourcePrefix.TrimEnd('.'));
        await _localizationService.DeleteLocaleResourcesAsync(PushoverResources.EnumPrefix);

        await base.UninstallAsync();
    }
}
