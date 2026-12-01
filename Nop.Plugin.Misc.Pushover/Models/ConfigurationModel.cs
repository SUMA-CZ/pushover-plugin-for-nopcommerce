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

    /// <summary>
    /// Shown only, never posted back into the settings
    /// </summary>
    [NopResourceDisplayName("Plugins.Misc.Pushover.Fields.LastError")]
    public string LastError { get; set; }

    [NopResourceDisplayName("Plugins.Misc.Pushover.Fields.Quota")]
    public string Quota { get; set; }

    #endregion

    #region Alerts

    [NopResourceDisplayName("Plugins.Misc.Pushover.Fields.IncludeCustomerName")]
    public bool IncludeCustomerName { get; set; }

    [NopResourceDisplayName("Plugins.Misc.Pushover.Fields.PushesPerRun")]
    public int PushesPerRun { get; set; }

    [NopResourceDisplayName("Plugins.Misc.Pushover.Fields.RepeatWindowMinutes")]
    public int RepeatWindowMinutes { get; set; }

    [NopResourceDisplayName("Plugins.Misc.Pushover.Fields.HistoryDays")]
    public int HistoryDays { get; set; }

    public List<EventAlertModel> EventAlerts { get; set; } = [];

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

    #endregion

    public HistorySearchModel History { get; set; } = new();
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

public record HistorySearchModel : BaseSearchModel;

public record HistoryListModel : BasePagedListModel<HistoryModel>;

public record HistoryModel : BaseNopEntityModel
{
    public DateTime CreatedOn { get; set; }

    public string Kind { get; set; }

    public string Title { get; set; }

    public string Text { get; set; }

    public string Priority { get; set; }

    public string Status { get; set; }

    public int Attempts { get; set; }

    public int Count { get; set; }

    public string Error { get; set; }
}
