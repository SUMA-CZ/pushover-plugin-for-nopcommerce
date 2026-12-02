using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Misc.Pushover.Models;

public record ConfigurationModel : BaseNopModel
{
    #region Connection

    [NopResourceDisplayName("Plugins.Misc.Pushover.Fields.AppToken")]
    public string AppToken { get; set; }

    [NopResourceDisplayName("Plugins.Misc.Pushover.Fields.UserKey")]
    public string UserKey { get; set; }

    [NopResourceDisplayName("Plugins.Misc.Pushover.Fields.Enabled")]
    public bool Enabled { get; set; }

    #endregion

    #region Alerts

    [NopResourceDisplayName("Plugins.Misc.Pushover.Fields.IncludeCustomerName")]
    public bool IncludeCustomerName { get; set; }

    public List<EventAlertModel> EventAlerts { get; set; } = [];

    #endregion

    #region Limits

    [NopResourceDisplayName("Plugins.Misc.Pushover.Fields.PushesPerRun")]
    public int PushesPerRun { get; set; }

    [NopResourceDisplayName("Plugins.Misc.Pushover.Fields.RepeatWindowMinutes")]
    public int RepeatWindowMinutes { get; set; }

    [NopResourceDisplayName("Plugins.Misc.Pushover.Fields.HistoryDays")]
    public int HistoryDays { get; set; }

    #endregion

    #region Log rules

    [NopResourceDisplayName("Plugins.Misc.Pushover.Fields.SkipNotFoundErrors")]
    public bool SkipNotFoundErrors { get; set; }

    public List<LogRuleModel> LogRules { get; set; } = [];

    public List<PresetModel> AvailablePresets { get; set; } = [];

    #endregion

    #region Lists

    public List<SelectListItem> AvailableSounds { get; set; } = [];

    public string SoundsError { get; set; }

    public List<SelectListItem> AvailableEventPriorities { get; set; } = [];

    public List<SelectListItem> AvailableRulePriorities { get; set; } = [];

    public List<SelectListItem> AvailableLevels { get; set; } = [];

    public List<SelectListItem> AvailableStatuses { get; set; } = [];

    #endregion

    /// <summary>
    /// Shown only, never posted back into the settings
    /// </summary>
    public StatusModel Status { get; set; } = new();

    public HistorySearchModel History { get; set; } = new();
}

public enum PluginState
{
    Active,
    Off,
    MissingKeys,
    Paused,
    KeysRejected
}

public record StatusModel
{
    public PluginState State { get; set; }

    public string PausedUntil { get; set; }

    public int? QuotaRemaining { get; set; }

    public int? QuotaLimit { get; set; }

    public string QuotaReset { get; set; }

    public string LastError { get; set; }

    public string LastErrorOn { get; set; }

    /// <summary>
    /// Pushes in the last 24 hours, by status
    /// </summary>
    public int Sent { get; set; }

    public int Failed { get; set; }

    public int Suppressed { get; set; }

    public int Queued { get; set; }
}

public record EventAlertModel
{
    public int Type { get; set; }

    public string Name { get; set; }

    public bool Enabled { get; set; }

    public int Priority { get; set; }

    public string Sound { get; set; }
}

public record LogRuleModel
{
    public string Name { get; set; }

    public int MinLevel { get; set; }

    public string Contains { get; set; }

    public int Priority { get; set; }

    public string Sound { get; set; }

    public bool Enabled { get; set; }
}

public record PresetModel(string Label, string Name, string Prefix);

public record HistorySearchModel : BaseSearchModel
{
    public int SearchStatusId { get; set; } = -1;
}

public record HistoryListModel : BasePagedListModel<HistoryModel>;

public record HistoryModel : BaseNopEntityModel
{
    public string CreatedOn { get; set; }

    public string Kind { get; set; }

    public string Title { get; set; }

    public string Text { get; set; }

    public string Url { get; set; }

    public int PriorityId { get; set; }

    public string Priority { get; set; }

    public int StatusId { get; set; }

    public string Status { get; set; }

    public int Attempts { get; set; }

    public int Count { get; set; }

    public string Error { get; set; }
}

public record TestModel
{
    public string AppToken { get; set; }

    public string UserKey { get; set; }
}
