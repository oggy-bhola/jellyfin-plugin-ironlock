using Jellyfin.Plugin.IronLock.Audit;
using Jellyfin.Plugin.IronLock.Security;
using Jellyfin.Plugin.IronLock.Services;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Plugins;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Jellyfin.Plugin.IronLock;

public sealed class PluginServiceRegistrator : IPluginServiceRegistrator
{
    public void RegisterServices(IServiceCollection services, IServerApplicationHost applicationHost)
    {
        services.AddSingleton<IronLockStore>();
        services.AddSingleton<AuditService>();
        services.AddSingleton<AccessDeniedNotifier>();
        services.AddSingleton<SessionGuard>();
        services.AddHostedService(provider => provider.GetRequiredService<SessionGuard>());
        services.AddScoped<ItemResolver>();
        services.AddScoped<PlaybackGuardFilter>();
        services.Configure<MvcOptions>(options => options.Filters.AddService<PlaybackGuardFilter>(int.MinValue + 100));
        services.AddTransient<IStartupFilter, LegacyHlsStartupFilter>();
    }
}
