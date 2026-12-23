using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Distribution;

namespace VirtualEconomyIndex.Worker.Distribution.DiscordBot;

/// <summary>One row of <c>bot_installations</c> per server.</summary>
internal sealed class DiscordInstallationLog(VirtualEconomyIndexDbContext context, TimeProvider timeProvider) : IDiscordInstallationLog
{
    public async Task RecordAsync(string serverIdentifier, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var platform = nameof(BotPlatform.Discord);
        await context.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO bot_installations (created_at_utc, platform, external_identifier, installed_at_utc, last_active_at_utc)
            VALUES ({now}, {platform}, {serverIdentifier}, {now}, {now})
            ON DUPLICATE KEY UPDATE last_active_at_utc = {now}, removed_at_utc = NULL
            """,
            cancellationToken).ConfigureAwait(false);
    }
}
