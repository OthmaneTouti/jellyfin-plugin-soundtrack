using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.Soundtrack.Models;

namespace Jellyfin.Plugin.Soundtrack.Providers;

/// <summary>
/// Interface for soundtrack data providers.
/// Implementations can source data from local files, APIs, or web scraping.
/// </summary>
public interface ISoundtrackProvider
{
    /// <summary>
    /// Gets the display name of this provider.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Gets the priority of this provider. Lower values are preferred.
    /// </summary>
    int Priority { get; }

    /// <summary>
    /// Gets a value indicating whether this provider is properly configured and ready to use.
    /// </summary>
    bool IsConfigured { get; }

    /// <summary>
    /// Gets soundtrack information for a movie or episode.
    /// </summary>
    /// <param name="imdbId">The IMDB ID (e.g., "tt1234567"), or null if unavailable.</param>
    /// <param name="tmdbId">The TMDB ID, or null if unavailable.</param>
    /// <param name="title">The title of the movie or episode.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Soundtrack info if found, null otherwise.</returns>
    Task<SoundtrackInfo?> GetSoundtrackAsync(
        string? imdbId,
        string? tmdbId,
        string? title,
        CancellationToken cancellationToken);
}
