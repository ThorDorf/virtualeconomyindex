using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Worker.Distribution.DiscordBot;

/// <summary>Answers one checked request in time, whatever happens behind it.</summary>
public sealed partial class DiscordInteractionHandler(
    IEnumerable<IDiscordSlashCommand> commands,
    DiscordCommandLimiter limiter,
    IDiscordInstallationLog installations,
    IStringLocalizer<DiscordBotText> text,
    IOptions<DiscordBotOptions> options,
    ILogger<DiscordInteractionHandler> logger)
{
    public async Task<DiscordAnswer> HandleAsync(DiscordInteraction interaction, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(interaction);
        if (interaction.Type == DiscordInteraction.Ping)
        {
            return DiscordMessages.PongAnswer;
        }

        var suggests = interaction.Type == DiscordInteraction.Suggestions;
        if (!limiter.Allows(interaction))
        {
            return suggests ? DiscordMessages.Suggest([]) : DiscordMessages.Private(text["TooMany"].Value);
        }

        var command = commands.FirstOrDefault(candidate => candidate.Definition.Name == interaction.CommandName);
        if (command is null)
        {
            return suggests ? DiscordMessages.Suggest([]) : DiscordMessages.Private(text["Failed"].Value);
        }

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(options.Value.ReplyDeadlineMilliseconds);
        try
        {
            if (suggests)
            {
                return DiscordMessages.Suggest(await command.SuggestAsync(interaction.Text, deadline.Token).ConfigureAwait(false));
            }

            var answer = await command.AnswerAsync(interaction.Text, deadline.Token).ConfigureAwait(false);
            if (interaction.InstalledServer is { } server)
            {
                await installations.RecordAsync(server, deadline.Token).ConfigureAwait(false);
            }

            return answer;
        }
#pragma warning disable CA1031 // Without an answer the member only sees that the bot is dead.
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
#pragma warning restore CA1031
        {
            LogFailed(logger, exception, interaction.CommandName);
            return suggests ? DiscordMessages.Suggest([]) : DiscordMessages.Private(text["Failed"].Value);
        }
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Error, Message = "The Discord command {CommandName} failed.")]
    private static partial void LogFailed(ILogger logger, Exception exception, string commandName);
}
