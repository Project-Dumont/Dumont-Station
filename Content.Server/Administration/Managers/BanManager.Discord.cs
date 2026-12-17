using Content.Server.Discord;
using Content.Shared._Gabystation.CCVar;
using Content.Server.Database;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Content.Server.Administration.Managers;

// Gabystation - Serverban & Roleban webhook
public sealed partial class BanManager
{
    [Dependency] private DiscordWebhook _discord = default!;

    [GeneratedRegex(@"^https://discord\.com/api/webhooks/(\d+)/((?!.*/).*)$")]
    private static partial Regex DiscordRegex();

    private WebhookData? _webhookData;

    private List<string> _rolebans = new();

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

            var hook = _webhookData.Value.ToIdentifier();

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
                Embeds = new List<WebhookEmbed>
                {
                    new()
                    {
                        Author = new WebhookEmbedAuthor
                        {
                            Name = "Banimento do servidor",
                            IconUrl = "https://cdn.discordapp.com/emojis/1129749368199712829.webp?size=40&quality=lossless",
                        },
                        Description = $"{message}",
                        Color = 0x0D6CFF,
                        Footer = new WebhookEmbedFooter
                        {
                            Text =  $"{footer}",
                        },
                    },
                },
            };

            await _discord.CreateMessage(hook, payload);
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
            await Task.Delay(2000); // Bandaid 
            if (_webhookData is null || _rolebans.Count == 0)
                return;

            var hook = _webhookData.Value.ToIdentifier();

            var rId = ban.RoundId?.ToString() ?? "?";

            var footer = Loc.GetString("ban-manager-notify-discord-footer",
                ("round", rId),
                ("id", id?.ToString() ?? "?"));

            var message = "...";
            _rolebans.Sort();
            var rolebans = string.Join(", ", _rolebans);

            if (ban.ExpirationTime is null)
                message = Loc.GetString("ban-manager-notify-discord-role-perma",
                ("admin", admin),
                ("role", rolebans),
                ("player", player),
                ("reason", ban.Reason));
            else
                message = Loc.GetString("ban-manager-notify-discord-role",
                ("admin", admin),
                ("player", player),
                ("role", rolebans),
                ("time", FormatTime(minutes)),
                ("reason", ban.Reason));

            var payload = new WebhookPayload
            {
                Embeds = new List<WebhookEmbed>
                {
                    new()
                    {
                        Author = new WebhookEmbedAuthor
                        {
                            Name = "Banimento de função do servidor",
                            IconUrl = "https://cdn.discordapp.com/emojis/1129749368199712829.webp?size=40&quality=lossless",
                        },
                        Description = $"{message}",
                        Color = 0x0D6CFF,
                        Footer = new WebhookEmbedFooter
                        {
                            Text =  $"{footer}",
                        },
                    },
                },
            };
            _rolebans.Clear();
            await _discord.CreateMessage(hook, payload);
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

    private async void OnWebhookChanged(string url)
    {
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

        _discord.TryGetWebhook(url, val => _webhookData = val);
    }
}

