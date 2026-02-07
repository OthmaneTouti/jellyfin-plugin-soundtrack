using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.Soundtrack.Services;
using MediaBrowser.Controller.Library;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.Soundtrack.Controllers;

/// <summary>
/// API controller for the Soundtrack Finder plugin.
/// </summary>
[Route("Soundtrack")]
[ApiController]
public class SoundtrackController : ControllerBase
{
    private readonly ILogger<SoundtrackController> _logger;
    private readonly SoundtrackService _soundtrackService;

    /// <summary>
    /// Initializes a new instance of the <see cref="SoundtrackController"/> class.
    /// </summary>
    public SoundtrackController(
        ILogger<SoundtrackController> logger,
        SoundtrackService soundtrackService)
    {
        _logger = logger;
        _soundtrackService = soundtrackService;
    }

    /// <summary>
    /// Gets the full soundtrack for a Jellyfin item.
    /// </summary>
    /// <param name="itemId">The Jellyfin item ID.</param>
    /// <returns>Soundtrack information with song list.</returns>
    [HttpGet("songs/{itemId}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSoundtrack(
        [FromRoute] Guid itemId,
        CancellationToken cancellationToken)
    {
        var soundtrack = await _soundtrackService.GetSoundtrackForItemAsync(itemId, cancellationToken)
            .ConfigureAwait(false);

        if (soundtrack == null)
        {
            return Ok(new
            {
                found = false,
                itemId = itemId.ToString(),
                message = "No soundtrack data available for this item.",
                songs = Array.Empty<object>()
            });
        }

        return Ok(new
        {
            found = true,
            itemId = soundtrack.ItemId,
            title = soundtrack.Title,
            imdbId = soundtrack.ImdbId,
            tmdbId = soundtrack.TmdbId,
            dataSource = soundtrack.DataSource,
            lastUpdated = soundtrack.LastUpdated,
            songs = soundtrack.Songs
        });
    }

    /// <summary>
    /// Gets the currently playing song based on playback position.
    /// </summary>
    /// <param name="itemId">The Jellyfin item ID.</param>
    /// <param name="position">Current playback position in seconds.</param>
    /// <returns>The currently playing song.</returns>
    [HttpGet("nowplaying/{itemId}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetNowPlaying(
        [FromRoute] Guid itemId,
        [FromQuery] double position,
        CancellationToken cancellationToken)
    {
        var result = await _soundtrackService.GetNowPlayingAsync(itemId, position, cancellationToken)
            .ConfigureAwait(false);

        return Ok(result);
    }

    /// <summary>
    /// Serves the plugin JavaScript bundle.
    /// </summary>
    /// <returns>The combined JavaScript file.</returns>
    [HttpGet("script")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetScript()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var js = LoadEmbeddedResource(assembly, "Jellyfin.Plugin.Soundtrack.js.plugin.js");

        if (string.IsNullOrEmpty(js))
        {
            return NotFound("Script not found");
        }

        return Content(js, "application/javascript");
    }

    /// <summary>
    /// Serves the plugin CSS styles.
    /// </summary>
    /// <returns>The CSS file.</returns>
    [HttpGet("styles")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetStyles()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var css = LoadEmbeddedResource(assembly, "Jellyfin.Plugin.Soundtrack.js.styles.css");

        if (string.IsNullOrEmpty(css))
        {
            return NotFound("Styles not found");
        }

        return Content(css, "text/css");
    }

    /// <summary>
    /// Returns plugin status and health information.
    /// </summary>
    /// <returns>Plugin status.</returns>
    [HttpGet("status")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetStatus()
    {
        var config = Plugin.Instance?.Configuration;

        return Ok(new
        {
            plugin = "Soundtrack Finder",
            version = Plugin.Instance?.Version?.ToString() ?? "unknown",
            enabled = config?.EnablePlayerButton ?? true,
            preferredDataSource = config?.PreferredDataSource ?? "manual",
            providers = _soundtrackService.GetProviderStatus(),
            dataDirectory = Plugin.Instance?.DataDirectoryPath
        });
    }

    /// <summary>
    /// Clears the soundtrack cache.
    /// </summary>
    /// <returns>Success confirmation.</returns>
    [HttpPost("cache/clear")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult ClearCache()
    {
        var cacheField = typeof(SoundtrackService)
            .GetField("_cache", BindingFlags.NonPublic | BindingFlags.Instance);

        if (cacheField?.GetValue(_soundtrackService) is CacheService cache)
        {
            cache.Clear();
        }

        return Ok(new { message = "Cache cleared" });
    }

    private static string LoadEmbeddedResource(Assembly assembly, string resourceName)
    {
        using var stream = assembly.GetManifestResourceStream(resourceName);
        if (stream == null)
        {
            return string.Empty;
        }

        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
