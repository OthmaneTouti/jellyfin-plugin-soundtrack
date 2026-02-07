using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.Soundtrack.Configuration;

/// <summary>
/// Plugin configuration for Soundtrack Finder.
/// </summary>
public class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>
    /// Gets or sets the TuneFind API key (optional, for future use).
    /// </summary>
    public string TuneFindApiKey { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the preferred data source.
    /// Options: "manual", "tunefind", "scraping".
    /// </summary>
    public string PreferredDataSource { get; set; } = "manual";

    /// <summary>
    /// Gets or sets a value indicating whether the plugin UI is enabled.
    /// </summary>
    public bool EnablePlayerButton { get; set; } = true;

    /// <summary>
    /// Gets or sets the cache duration in hours.
    /// </summary>
    public int CacheDurationHours { get; set; } = 168; // 1 week

    /// <summary>
    /// Gets or sets a value indicating whether to show the "now playing" highlight.
    /// </summary>
    public bool EnableNowPlaying { get; set; } = true;

    /// <summary>
    /// Gets or sets the now playing poll interval in seconds.
    /// </summary>
    public int NowPlayingPollSeconds { get; set; } = 3;
}
