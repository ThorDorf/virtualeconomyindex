using System.Net.Http.Json;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Distribution.Channels.Telegram;
using VirtualEconomyIndex.Worker.Distribution.Core;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Distribution.TelegramBot;

/// <summary>Tells Telegram once a day where to send questions and which commands to show. Sending the same again changes nothing.</summary>
public sealed class TelegramRegistrationJob(
    IHttpClientFactory clients,
    IStringLocalizer<TelegramBotText> words,
    IOptions<TelegramBotOptions> options,
    IOptions<TelegramChannelOptions> channel,
    IOptions<DistributionOptions> distribution) : IBackgroundJob
{
    internal const string HttpClientName = "DistributionTelegramBot";

    private static readonly string[] Updates = ["message", "inline_query"];

    public string Name => nameof(TelegramRegistrationJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        var token = channel.Value.BotToken;
        if (!options.Value.Enabled || token.Length == 0)
        {
            return JobStepResult.Completed(0, 0, "the Telegram bot is not switched on");
        }

        using var client = clients.CreateClient(HttpClientName);
        await CallAsync("setWebhook", new
        {
            url = distribution.Value.SiteBaseUrl.TrimEnd('/') + TelegramUpdateEndpointModule.Path,
            secret_token = TelegramSecret.Of(token),
            allowed_updates = Updates,
        }).ConfigureAwait(false);
        await CallAsync("setMyCommands", new { commands = new[] { new { command = "price", description = words["PriceDescription"].Value } } }).ConfigureAwait(false);
        return JobStepResult.Completed(2, 0, "the address and the command are registered");

        async Task CallAsync(string method, object body)
        {
            using var response = await client.PostAsJsonAsync(new Uri($"{channel.Value.ServiceUrl}bot{token}/{method}"), body, cancellationToken).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
        }
    }
}
