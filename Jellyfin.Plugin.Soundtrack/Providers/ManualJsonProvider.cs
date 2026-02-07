using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.Soundtrack.Models;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.Soundtrack.Providers;

/// <summary>
/// Provides soundtrack data from manually curated JSON files.
/// JSON files are stored in the plugin data directory, named by IMDB ID (e.g., tt1234567.json)
/// or by TMDB ID (e.g., tmdb_12345.json).
/// </summary>
public class ManualJsonProvider : ISoundtrackProvider
{
    private readonly ILogger<ManualJsonProvider> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    /// <summary>
    /// Initializes a new instance of the <see cref="ManualJsonProvider"/> class.
    /// </summary>
    /// <param name="logger">Logger instance.</param>
    public ManualJsonProvider(ILogger<ManualJsonProvider> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public string Name => "Manual JSON";

    /// <inheritdoc />
    public int Priority => 100; // Lowest priority — fallback

    /// <inheritdoc />
    public bool IsConfigured => true; // Always available

    /// <inheritdoc />
    public async Task<SoundtrackInfo?> GetSoundtrackAsync(
        string? imdbId,
        string? tmdbId,
        string? title,
        CancellationToken cancellationToken)
    {
        var plugin = Plugin.Instance;
        if (plugin == null)
        {
            return null;
        }

        var dataDir = plugin.DataDirectoryPath;
        if (!Directory.Exists(dataDir))
        {
            return null;
        }

        // Try to find by IMDB ID first
        if (!string.IsNullOrEmpty(imdbId))
        {
            var imdbPath = Path.Combine(dataDir, $"{imdbId}.json");
            var result = await TryLoadJsonFileAsync(imdbPath, cancellationToken).ConfigureAwait(false);
            if (result != null)
            {
                _logger.LogInformation("Found manual soundtrack data for IMDB ID: {ImdbId}", imdbId);
                result.ImdbId = imdbId;
                result.DataSource = Name;
                return result;
            }
        }

        // Try by TMDB ID
        if (!string.IsNullOrEmpty(tmdbId))
        {
            var tmdbPath = Path.Combine(dataDir, $"tmdb_{tmdbId}.json");
            var result = await TryLoadJsonFileAsync(tmdbPath, cancellationToken).ConfigureAwait(false);
            if (result != null)
            {
                _logger.LogInformation("Found manual soundtrack data for TMDB ID: {TmdbId}", tmdbId);
                result.TmdbId = tmdbId;
                result.DataSource = Name;
                return result;
            }
        }

        // Try by sanitized title
        if (!string.IsNullOrEmpty(title))
        {
            var sanitized = SanitizeFileName(title);
            var titlePath = Path.Combine(dataDir, $"{sanitized}.json");
            var result = await TryLoadJsonFileAsync(titlePath, cancellationToken).ConfigureAwait(false);
            if (result != null)
            {
                _logger.LogInformation("Found manual soundtrack data for title: {Title}", title);
                result.Title = title;
                result.DataSource = Name;
                return result;
            }
        }

        return null;
    }

    private async Task<SoundtrackInfo?> TryLoadJsonFileAsync(string path, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            var json = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
            return JsonSerializer.Deserialize<SoundtrackInfo>(json, JsonOptions);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse soundtrack JSON file: {Path}", path);
            return null;
        }
    }

    private static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var sanitized = string.Join("_", name.Split(invalid, StringSplitOptions.RemoveEmptyEntries));
        return sanitized.ToLowerInvariant().Replace(" ", "_");
    }
}
