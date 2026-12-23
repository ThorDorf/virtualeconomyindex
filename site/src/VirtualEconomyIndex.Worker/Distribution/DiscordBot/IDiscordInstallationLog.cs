namespace VirtualEconomyIndex.Worker.Distribution.DiscordBot;

/// <summary>Which servers use the bot. The bot hears nothing when it is added, so the first command of a server counts.</summary>
public interface IDiscordInstallationLog
{
    Task RecordAsync(string serverIdentifier, CancellationToken cancellationToken);
}
