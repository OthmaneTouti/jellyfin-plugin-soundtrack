using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Jellyfin.Plugin.Soundtrack.Models;

/// <summary>
/// Represents the full soundtrack information for a movie or TV episode.
/// </summary>
public class SoundtrackInfo
{
    /// <summary>
    /// Gets or sets the Jellyfin item ID.
    /// </summary>
    [JsonPropertyName("itemId")]
    public string ItemId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the IMDB ID (e.g., "tt1234567").
    /// </summary>
    [JsonPropertyName("imdbId")]
    public string? ImdbId { get; set; }

    /// <summary>
    /// Gets or sets the TMDB ID.
    /// </summary>
    [JsonPropertyName("tmdbId")]
    public string? TmdbId { get; set; }

    /// <summary>
    /// Gets or sets the movie or episode title.
    /// </summary>
    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the list of songs in the soundtrack.
    /// </summary>
    [JsonPropertyName("songs")]
    public List<SongEntry> Songs { get; set; } = new();

    /// <summary>
    /// Gets or sets the data source that provided this information.
    /// </summary>
    [JsonPropertyName("dataSource")]
    public string DataSource { get; set; } = "manual";

    /// <summary>
    /// Gets or sets when this data was last updated.
    /// </summary>
    [JsonPropertyName("lastUpdated")]
    public DateTime? LastUpdated { get; set; }
}
