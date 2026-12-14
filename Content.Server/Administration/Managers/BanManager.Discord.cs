using Content.Server.Discord;
using Content.Shared._Gabystation.CCVar;
using Content.Server.Database;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Content.Server.Administration.Managers;

// Gabystation - Serverban & Roleban webhook
public sealed partial class BanManager
{
    [Dependency] private DiscordWebhook _discord = default!;

    [GeneratedRegex(@"^https://discord\.com/api/webhooks/(\d+)/((?!.*/).*)$")]
    private static partial Regex DiscordRegex();

    private string _webhookUrl = string.Empty;
    private WebhookData? _webhookData;

    private readonly HttpClient _httpClient = new();

    private void InitializeDiscord()
    {
        _cfg.OnValueChanged(GabyCVars.BanDiscordWebhook, OnWebhookChanged, true);
    }
    // TODO: This is shitcode, revamp.
    // TODO: Embed.

    /// <summary>
    /// Send to webhook a server ban message.
    /// </summary>
    private async void SendServerBanWebhook(ServerBanDef ban, string player, string admin, uint? minutes, int? id)
    {
        try
        {
            if (_webhookData is null)
                return;

            var rId = ban.RoundId?.ToString() ?? "?";

            var footer = Loc.GetString("ban-manager-notify-discord-footer",
                ("round", rId),
                ("id", id?.ToString() ?? "?")); // Todo: fallback

            var message = "...";

            if (ban.ExpirationTime is null)
                message = Loc.GetString("ban-manager-notify-discord-perma",
                ("admin", admin),
                ("player", player),
                ("reason", ban.Reason));
            else
                message = Loc.GetString("ban-manager-notify-discord",
                ("admin", admin),
                ("player", player),
                ("time", FormatTime(minutes)),
                ("reason", ban.Reason));

            var payload = new WebhookPayload
            {
                Embeds = new List<Embed>
                {
                    new()
                    {
                        Author = new EmbedAuthor
                        {
                            Name = "Banimento do servidor",
                            IconUrl = "https://cdn.discordapp.com/emojis/1129749368199712829.webp?size=40&quality=lossless",
                        },
                        Description = $"{message}",
                        Color = 0x0D6CFF,
                        Footer = new EmbedFooter
                        {
                            Text =  $"{footer}",
                        },
                    },
                },
            };

            await SendWebhook(payload);
        }
        catch (Exception e)
        {
            _sawmill.Error($"Failed to send ban information to webhook!\n{e}");
        }
    }

    /// <summary>
    /// Send to webhook a role ban message.
    /// </summary>
    private async void SendRoleBanWebhook(ServerRoleBanDef ban, string player, string admin, uint? minutes, int? id)
    { //roleban is SHIT, it send a message to every role
        try
        {
            if (_webhookData is null)
                return;

            var rId = ban.RoundId?.ToString() ?? "?";

            var footer = Loc.GetString("ban-manager-notify-discord-footer",
                ("round", rId),
                ("id", id?.ToString() ?? "?"));

            var message = "...";

            if (ban.ExpirationTime is null)
                message = Loc.GetString("ban-manager-notify-discord-role-perma",
                ("admin", admin),
                ("role", ban.Role),
                ("player", player),
                ("reason", ban.Reason));
            else
                message = Loc.GetString("ban-manager-notify-discord-role",
                ("admin", admin),
                ("player", player),
                ("role", ban.Role),
                ("time", FormatTime(minutes)),
                ("reason", ban.Reason));

            var payload = new WebhookPayload
            {
                Embeds = new List<Embed>
                {
                    new()
                    {
                        Author = new EmbedAuthor
                        {
                            Name = "Banimento de função do servidor",
                            IconUrl = "https://cdn.discordapp.com/emojis/1129749368199712829.webp?size=40&quality=lossless",
                        },
                        Description = $"{message}",
                        Color = 0x0D6CFF,
                        Footer = new EmbedFooter
                        {
                            Text =  $"{footer}",
                        },
                    },
                },
            };

            await SendWebhook(payload);
        }
        catch (Exception e)
        {
            _sawmill.Error($"Failed to send roleban information to webhook!\n{e}");
        }
    }

    private string FormatTime(uint? time)
    {
        if (time is null)
            return Loc.GetString("ban-manager-notify-discord-permanent");

        var minutes = time ?? 0;

        if (minutes < 60)
            return Loc.GetString("ban-manager-notify-discord-formart-minutes", ("minutes", minutes));

        if (minutes < 1440)
            return Loc.GetString("ban-manager-notify-discord-formart-hours", ("hours", minutes / 60));

        return Loc.GetString("ban-manager-notify-discord-formart-days", ("days", minutes / 1440));
    }

    private async Task SendWebhook(WebhookPayload payload)
    {
        if (_webhookUrl == string.Empty) return;

        var request = await _httpClient.PostAsync($"{_webhookUrl}?wait=true",
            new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json"));

        var content = await request.Content.ReadAsStringAsync();
        if (!request.IsSuccessStatusCode)
        {
            _sawmill.Log(LogLevel.Error, $"Discord returned bad status code when posting message (perhaps the message is too long?): {request.StatusCode}\nResponse: {content}");
            return;
        }

        var id = JsonNode.Parse(content)?["id"];
        if (id == null)
        {
            _sawmill.Log(LogLevel.Error, $"Could not find id in json-content returned from discord webhook: {content}");
            return;
        }
    }

    private async void OnWebhookChanged(string url)
    {
        _webhookUrl = url;

        if (url == string.Empty)
            return;

        // Basic sanity check and capturing webhook ID and token
        var match = DiscordRegex().Match(url);

        if (!match.Success)
        {
            // TODO: Ideally, CVar validation during setting should be better integrated
            _sawmill.Warning("Webhook URL does not appear to be valid. Using anyways...");
            return;
        }

        if (match.Groups.Count <= 2)
        {
            _sawmill.Error("Could not get webhook ID or token.");
            return;
        }

        var webhookId = match.Groups[1].Value;
        var webhookToken = match.Groups[2].Value;

        // Fire and forget
        _webhookData = await GetWebhookData(webhookId, webhookToken);
    }

    private async Task<WebhookData?> GetWebhookData(string id, string token)
    {
        var response = await _httpClient.GetAsync($"https://discord.com/api/v10/webhooks/{id}/{token}");

        var content = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            _sawmill.Log(LogLevel.Error,
                $"Discord returned bad status code when trying to get webhook data (perhaps the webhook URL is invalid?): {response.StatusCode}\nResponse: {content}");
            return null;
        }

        return JsonSerializer.Deserialize<WebhookData>(content);
    }

    // https://discord.com/developers/docs/resources/message#message-object-message-structure
    private struct WebhookPayload
    {
        [JsonPropertyName("embeds")]
        public List<Embed>? Embeds { get; set; } = null;

        public WebhookPayload()
        {
        }
    }

    // https://discord.com/developers/docs/resources/message#embed-object-embed-structure
    private struct Embed
    {
        [JsonPropertyName("author")]
        public EmbedAuthor? Author { get; set; } = null;

        [JsonPropertyName("description")]
        public string Description { get; set; } = "";

        [JsonPropertyName("color")]
        public int Color { get; set; } = 0;

        [JsonPropertyName("footer")]
        public EmbedFooter? Footer { get; set; } = null;
        public Embed()
        {
        }
    }

    // https://docs.discord.com/developers/resources/message#embed-object-embed-author-structure
    private struct EmbedAuthor
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = "";

        [JsonPropertyName("icon_url")]
        public string? IconUrl { get; set; } = null;

        public EmbedAuthor()
        {
        }
    }

    // https://discord.com/developers/docs/resources/message#embed-object-embed-footer-structure
    private struct EmbedFooter
    {
        [JsonPropertyName("text")]
        public string Text { get; set; } = "";

        public EmbedFooter()
        {
        }
    }

}

