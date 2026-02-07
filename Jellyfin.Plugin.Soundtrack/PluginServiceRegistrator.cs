using Jellyfin.Plugin.Soundtrack.Providers;
using Jellyfin.Plugin.Soundtrack.Services;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Plugins;
using Microsoft.Extensions.DependencyInjection;

namespace Jellyfin.Plugin.Soundtrack;

/// <summary>
/// Registers plugin services into the Jellyfin DI container.
/// </summary>
public class PluginServiceRegistrator : IPluginServiceRegistrator
{
    /// <inheritdoc />
    public void RegisterServices(IServiceCollection serviceCollection, IServerApplicationHost applicationHost)
    {
        serviceCollection.AddSingleton<ISoundtrackProvider, ManualJsonProvider>();
        serviceCollection.AddSingleton<CacheService>();
        serviceCollection.AddSingleton<SoundtrackService>();
        serviceCollection.AddHostedService<StartupService>();
    }
}
