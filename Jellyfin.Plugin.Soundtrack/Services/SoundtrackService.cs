using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.Soundtrack.Models;
using Jellyfin.Plugin.Soundtrack.Providers;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Entities;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.Soundtrack.Services;

/// <summary>
/// Main service that orchestrates soundtrack lookups across providers.
/// </summary>
public class SoundtrackService
{
    private readonly ILogger<SoundtrackService> _logger;
    private readonly ILibraryManager _libraryManager;
    private readonly IEnumerable<ISoundtrackProvider> _providers;
    private readonly CacheService _cache;

    /// <summary>
    /// Initializes a new instance of the <see cref="SoundtrackService"/> class.
    /// </summary>
    public SoundtrackService(
        ILogger<SoundtrackService> logger,
        ILibraryManager libraryManager,
        IEnumerable<ISoundtrackProvider> providers,
        CacheService cache)
    {
        _logger = logger;
        _libraryManager = libraryManager;
        _providers = providers.OrderBy(p => p.Priority);
        _cache = cache;
    }

    /// <summary>
    /// Gets soundtrack information for a Jellyfin item by its ID.
    /// </summary>
    /// <param name="itemId">The Jellyfin item ID (GUID).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Soundtrack info if found, null otherwise.</returns>
    public async Task<SoundtrackInfo?> GetSoundtrackForItemAsync(Guid itemId, CancellationToken cancellationToken)
    {
        // Look up the item in Jellyfin's library
        var item = _libraryManager.GetItemById(itemId);
        if (item == null)
        {
            _logger.LogWarning("Item not found: {ItemId}", itemId);
            return null;
        }

        // Extract external provider IDs
        var imdbId = item.GetProviderId(MediaBrowser.Model.Entities.MetadataProvider.Imdb);
        var tmdbId = item.GetProviderId(MediaBrowser.Model.Entities.MetadataProvider.Tmdb);
        var title = item.Name;

        // For episodes, also get series info for context
        if (item is Episode episode)
        {
            var seriesName = episode.SeriesName;
            var seasonNumber = episode.ParentIndexNumber;
            var episodeNumber = episode.IndexNumber;
            title = $"{seriesName} S{seasonNumber:D2}E{episodeNumber:D2} - {episode.Name}";
        }

        _logger.LogInformation(
            "Looking up soundtrack for: {Title} (IMDB: {ImdbId}, TMDB: {TmdbId})",
            title, imdbId ?? "N/A", tmdbId ?? "N/A");

        // Check cache first
        var cacheKey = imdbId ?? tmdbId ?? itemId.ToString();
        if (_cache.TryGet(cacheKey, out var cached) && cached != null)
        {
            cached.ItemId = itemId.ToString();
            return cached;
        }

        // Query providers in priority order
        foreach (var provider in _providers)
        {
            if (!provider.IsConfigured)
            {
                _logger.LogDebug("Skipping unconfigured provider: {Provider}", provider.Name);
                continue;
            }

            try
            {
                var result = await provider.GetSoundtrackAsync(imdbId, tmdbId, title, cancellationToken)
                    .ConfigureAwait(false);

                if (result != null && result.Songs.Count > 0)
                {
                    result.ItemId = itemId.ToString();
                    result.Title = title;
                    result.ImdbId ??= imdbId;
                    result.TmdbId ??= tmdbId;
                    result.LastUpdated ??= DateTime.UtcNow;

                    // Cache the result
                    _cache.Set(cacheKey, result);

                    _logger.LogInformation(
                        "Found {Count} songs for {Title} via {Provider}",
                        result.Songs.Count, title, provider.Name);

                    return result;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error querying provider {Provider} for {Title}", provider.Name, title);
            }
        }

        _logger.LogInformation("No soundtrack data found for: {Title}", title);
        return null;
    }

    /// <summary>
    /// Gets the currently playing song based on playback position.
    /// </summary>
    /// <param name="itemId">The Jellyfin item ID.</param>
    /// <param name="positionSeconds">Current playback position in seconds.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The currently playing song info.</returns>
    public async Task<SongPlayingNow> GetNowPlayingAsync(
        Guid itemId,
        double positionSeconds,
        CancellationToken cancellationToken)
    {
        var result = new SongPlayingNow { Position = positionSeconds };

        var soundtrack = await GetSoundtrackForItemAsync(itemId, cancellationToken).ConfigureAwait(false);
        if (soundtrack == null)
        {
            return result;
        }

        // Find the song that matches the current timestamp
        for (int i = 0; i < soundtrack.Songs.Count; i++)
        {
            var song = soundtrack.Songs[i];
            if (song.TimestampStart.HasValue && song.TimestampEnd.HasValue)
            {
                if (positionSeconds >= song.TimestampStart.Value && positionSeconds <= song.TimestampEnd.Value)
                {
                    result.Song = song;
                    result.Index = i;
                    result.Found = true;
                    return result;
                }
            }
            else if (song.TimestampStart.HasValue && !song.TimestampEnd.HasValue)
            {
                // If only start time is provided, check if we're past the start
                // and before the next song's start
                var nextStart = i + 1 < soundtrack.Songs.Count
                    ? soundtrack.Songs[i + 1].TimestampStart
                    : null;

                if (positionSeconds >= song.TimestampStart.Value &&
                    (!nextStart.HasValue || positionSeconds < nextStart.Value))
                {
                    result.Song = song;
                    result.Index = i;
                    result.Found = true;
                    return result;
                }
            }
        }

        return result;
    }

    /// <summary>
    /// Gets the names of all configured providers.
    /// </summary>
    /// <returns>List of provider info.</returns>
    public IEnumerable<object> GetProviderStatus()
    {
        return _providers.Select(p => new
        {
            p.Name,
            p.Priority,
            p.IsConfigured
        });
    }
}
