using System.Text.Json.Serialization;

namespace Jellyfin.Plugin.Soundtrack.Models;

/// <summary>
/// Represents the currently playing song based on playback position.
/// </summary>
public class SongPlayingNow
{
    /// <summary>
    /// Gets or sets the current song entry, or null if no song is matched.
    /// </summary>
    [JsonPropertyName("song")]
    public SongEntry? Song { get; set; }

    /// <summary>
    /// Gets or sets the index of the current song in the soundtrack list.
    /// </summary>
    [JsonPropertyName("index")]
    public int? Index { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a song was found for the current position.
    /// </summary>
    [JsonPropertyName("found")]
    public bool Found { get; set; }

    /// <summary>
    /// Gets or sets the playback position in seconds that was queried.
    /// </summary>
    [JsonPropertyName("position")]
    public double Position { get; set; }
}
