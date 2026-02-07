using System;
using System.Collections.Concurrent;
using Jellyfin.Plugin.Soundtrack.Models;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.Soundtrack.Services;

/// <summary>
/// In-memory cache for soundtrack data to avoid repeated provider lookups.
/// </summary>
public class CacheService
{
    private readonly ILogger<CacheService> _logger;
    private readonly ConcurrentDictionary<string, CacheEntry> _cache = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="CacheService"/> class.
    /// </summary>
    /// <param name="logger">Logger instance.</param>
    public CacheService(ILogger<CacheService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Try to get a cached soundtrack.
    /// </summary>
    /// <param name="key">Cache key (typically IMDB ID or item ID).</param>
    /// <param name="info">The cached soundtrack info, if found and not expired.</param>
    /// <returns>True if a valid cache entry was found.</returns>
    public bool TryGet(string key, out SoundtrackInfo? info)
    {
        info = null;
        if (!_cache.TryGetValue(key, out var entry))
        {
            return false;
        }

        var config = Plugin.Instance?.Configuration;
        var maxAge = TimeSpan.FromHours(config?.CacheDurationHours ?? 168);

        if (DateTime.UtcNow - entry.CachedAt > maxAge)
        {
            _cache.TryRemove(key, out _);
            _logger.LogDebug("Cache expired for key: {Key}", key);
            return false;
        }

        info = entry.Data;
        _logger.LogDebug("Cache hit for key: {Key}", key);
        return true;
    }

    /// <summary>
    /// Store a soundtrack in the cache.
    /// </summary>
    /// <param name="key">Cache key.</param>
    /// <param name="info">Soundtrack info to cache.</param>
    public void Set(string key, SoundtrackInfo info)
    {
        _cache[key] = new CacheEntry
        {
            Data = info,
            CachedAt = DateTime.UtcNow
        };

        _logger.LogDebug("Cached soundtrack for key: {Key} ({Count} songs)", key, info.Songs.Count);
    }

    /// <summary>
    /// Clear the entire cache.
    /// </summary>
    public void Clear()
    {
        _cache.Clear();
        _logger.LogInformation("Soundtrack cache cleared");
    }

    private sealed class CacheEntry
    {
        public required SoundtrackInfo Data { get; set; }

        public DateTime CachedAt { get; set; }
    }
}
