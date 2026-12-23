namespace VirtualEconomyIndex.Worker.Distribution.DiscordBot;

/// <summary>One command of the bot with one text field. A new command only needs an implementation that is registered as this service.</summary>
public interface IDiscordSlashCommand
{
    DiscordCommandDefinition Definition { get; }

    /// <summary>What the member may mean, while the member types.</summary>
    Task<IReadOnlyList<DiscordChoice>> SuggestAsync(string text, CancellationToken cancellationToken);

    /// <summary>The text is a chosen suggestion or whatever the member typed.</summary>
    Task<DiscordAnswer> AnswerAsync(string text, CancellationToken cancellationToken);
}
