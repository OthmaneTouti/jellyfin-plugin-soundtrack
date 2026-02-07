using System;
using System.Collections.Generic;
using Jellyfin.Plugin.Soundtrack.Configuration;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.Soundtrack;

/// <summary>
/// Soundtrack Finder plugin for Jellyfin.
/// Shows what songs play during movies and TV episodes.
/// </summary>
public class Plugin : BasePlugin<PluginConfiguration>, IHasWebPages
{
    /// <summary>
    /// Plugin unique identifier.
    /// </summary>
    public static readonly Guid PluginId = new("b8f5e4d3-2a1c-4f6e-9d8b-7c3a5e1f0d2b");

    /// <summary>
    /// Initializes a new instance of the <see cref="Plugin"/> class.
    /// </summary>
    /// <param name="applicationPaths">Instance of the <see cref="IApplicationPaths"/> interface.</param>
    /// <param name="xmlSerializer">Instance of the <see cref="IXmlSerializer"/> interface.</param>
    public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
        : base(applicationPaths, xmlSerializer)
    {
        Instance = this;

        // Ensure data directory exists for manual JSON files
        var dataDir = Path.Combine(applicationPaths.PluginConfigurationsPath, "Soundtrack Finder", "data");
        if (!Directory.Exists(dataDir))
        {
            Directory.CreateDirectory(dataDir);
        }
    }

    /// <summary>
    /// Gets the current plugin instance.
    /// </summary>
    public static Plugin? Instance { get; private set; }

    /// <inheritdoc />
    public override string Name => "Soundtrack Finder";

    /// <inheritdoc />
    public override Guid Id => PluginId;

    /// <inheritdoc />
    public override string Description => "Shows what songs play during movies and TV episodes. Adds a music button to the video player with soundtrack information.";

    /// <summary>
    /// Gets the plugin data directory path.
    /// </summary>
    public string DataDirectoryPath => Path.Combine(ApplicationPaths.PluginConfigurationsPath, "Soundtrack Finder", "data");

    /// <inheritdoc />
    public IEnumerable<PluginPageInfo> GetPages()
    {
        return new[]
        {
            new PluginPageInfo
            {
                Name = Name,
                EmbeddedResourcePath = GetType().Namespace + ".Configuration.configPage.html"
            }
        };
    }
}
