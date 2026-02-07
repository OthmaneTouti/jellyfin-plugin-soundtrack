using System.Text.Json.Serialization;

namespace Jellyfin.Plugin.Soundtrack.Helpers;

/// <summary>
/// Provides HTML transformation to inject the Soundtrack Finder script into index.html.
/// Works with the File Transformation plugin to intercept index.html responses.
/// </summary>
public static class TransformationPatches
{
    private const string StartComment = "<!-- BEGIN Soundtrack Finder Plugin -->";
    private const string EndComment = "<!-- END Soundtrack Finder Plugin -->";

    private const string InjectionBlock = $"""
        {StartComment}
        <link rel="stylesheet" href="/Soundtrack/styles">
        <script src="/Soundtrack/script" defer></script>
        {EndComment}
        """;

    /// <summary>
    /// Transforms the index.html content by injecting the plugin script tags.
    /// Called by the File Transformation plugin.
    /// </summary>
    /// <param name="content">The patch request payload containing the HTML content.</param>
    /// <returns>The modified HTML content with injected scripts.</returns>
    public static string IndexHtml(PatchRequestPayload content)
    {
        if (string.IsNullOrEmpty(content.Contents))
        {
            return content.Contents ?? string.Empty;
        }

        // Safety check: only inject into actual HTML documents, not JS chunks
        // that happen to match the filename pattern
        if (!content.Contents.Contains("</body>", System.StringComparison.OrdinalIgnoreCase))
        {
            return content.Contents;
        }

        // Don't inject twice
        if (content.Contents.Contains(StartComment, System.StringComparison.Ordinal))
        {
            return content.Contents;
        }

        // Inject before </body>
        return content.Contents.Replace(
            "</body>",
            $"{InjectionBlock}\n</body>",
            System.StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>
/// Payload model for the File Transformation plugin's patch request.
/// </summary>
public class PatchRequestPayload
{
    /// <summary>
    /// Gets or sets the HTML contents to transform.
    /// </summary>
    [JsonPropertyName("contents")]
    public string? Contents { get; set; }
}
