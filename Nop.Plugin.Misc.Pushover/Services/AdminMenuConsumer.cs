using Nop.Services.Plugins;
using Nop.Services.Security;
using Nop.Web.Framework.Events;

namespace Nop.Plugin.Misc.Pushover.Services;

/// <summary>
/// Adds a link to the configuration page under Admin → Configuration, before "Local plugins"
/// </summary>
public class AdminMenuConsumer : BaseAdminMenuCreatedEventConsumer
{
    private readonly IPermissionService _permissionService;

    public AdminMenuConsumer(IPluginManager<IPlugin> pluginManager, IPermissionService permissionService) : base(pluginManager)
    {
        _permissionService = permissionService;
    }

    protected override Task<bool> CheckAccessAsync() =>
        _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PLUGINS);

    protected override string PluginSystemName => PushoverDefaults.SystemName;

    protected override string BeforeMenuSystemName => "Local plugins";
}
