using System.Text.Json.Serialization;

namespace Content.Server.Discord;

// https://docs.discord.com/developers/resources/message#embed-object-embed-author-structure
public struct WebhookEmbedAuthor
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("icon_url")]
    public string? IconUrl { get; set; } = null;

    public WebhookEmbedAuthor()
    {
    }
}