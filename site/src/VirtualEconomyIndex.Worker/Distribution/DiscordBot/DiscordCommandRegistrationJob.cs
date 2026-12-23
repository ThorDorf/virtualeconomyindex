using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Distribution.DiscordBot;

/// <summary>Tells Discord once a day which commands the bot has. Sending the same list again changes nothing.</summary>
public sealed class DiscordCommandRegistrationJob(
    IEnumerable<IDiscordSlashCommand> commands,
    IHttpClientFactory clients,
    IOptions<DiscordBotOptions> options) : IBackgroundJob
{
    internal const string HttpClientName = "DistributionDiscordBot";

    public string Name => nameof(DiscordCommandRegistrationJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (!settings.IsConfigured || settings.BotToken.Length == 0 || settings.ApplicationIdentifier.Length == 0)
        {
            return JobStepResult.Completed(0, 0, "the Discord bot is not switched on");
        }

        var definitions = commands.Select(command => command.Definition).ToList();
        using var client = clients.CreateClient(HttpClientName);
        using var request = new HttpRequestMessage(HttpMethod.Put, new Uri($"applications/{settings.ApplicationIdentifier}/commands", UriKind.Relative))
        {
            Content = JsonContent.Create(definitions, options: DiscordMessages.Json),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bot", settings.BotToken);
        using var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        return JobStepResult.Completed(definitions.Count, 0, "commands registered");
    }
}
