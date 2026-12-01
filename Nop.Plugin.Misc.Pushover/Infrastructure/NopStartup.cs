using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nop.Core.Infrastructure;
using Nop.Plugin.Misc.Pushover.Services;
using Nop.Web.Framework.Infrastructure.Extensions;

namespace Nop.Plugin.Misc.Pushover.Infrastructure;

public class NopStartup : INopStartup
{
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpClient<PushoverClient>().WithProxy();
        services.AddScoped<AlertQueue>();
        services.AddScoped<AlertTexts>();
    }

    public void Configure(IApplicationBuilder application)
    {
    }

    public int Order => 3000;
}
