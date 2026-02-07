using System.Text.Json.Serialization;

namespace Jellyfin.Plugin.Soundtrack.Models;

/// <summary>
/// Represents a single song in a movie or TV episode soundtrack.
/// </summary>
public class SongEntry
{
    /// <summary>
    /// Gets or sets the song title.
    /// </summary>
    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the artist or band name.
    /// </summary>
    [JsonPropertyName("artist")]
    public string Artist { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the release year.
    /// </summary>
    [JsonPropertyName("year")]
    public int? Year { get; set; }

    /// <summary>
    /// Gets or sets the album art URL (optional).
    /// </summary>
    [JsonPropertyName("albumArtUrl")]
    public string? AlbumArtUrl { get; set; }

    /// <summary>
    /// Gets or sets the timestamp (seconds) when the song starts playing in the movie.
    /// </summary>
    [JsonPropertyName("timestampStart")]
    public double? TimestampStart { get; set; }

    /// <summary>
    /// Gets or sets the timestamp (seconds) when the song stops playing.
    /// </summary>
    [JsonPropertyName("timestampEnd")]
    public double? TimestampEnd { get; set; }

    /// <summary>
    /// Gets or sets a description of the scene where the song plays.
    /// </summary>
    [JsonPropertyName("sceneDescription")]
    public string? SceneDescription { get; set; }

    /// <summary>
    /// Gets or sets the Apple Music URL (future).
    /// </summary>
    [JsonPropertyName("appleMusicUrl")]
    public string? AppleMusicUrl { get; set; }

    /// <summary>
    /// Gets or sets the YouTube Music URL (future).
    /// </summary>
    [JsonPropertyName("youtubeMusicUrl")]
    public string? YouTubeMusicUrl { get; set; }

    /// <summary>
    /// Gets or sets the Spotify URL (future).
    /// </summary>
    [JsonPropertyName("spotifyUrl")]
    public string? SpotifyUrl { get; set; }
}
