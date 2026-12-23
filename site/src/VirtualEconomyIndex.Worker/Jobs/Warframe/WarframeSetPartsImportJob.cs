using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.Connectors.WarframeMarket;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.Warframe;

/// <summary>
/// Asks once for the parts of every set in the catalogue, one request per set, and keeps them with the set, so that its page can
/// compare the set with its parts. A request that fails is tried again in the next run.
/// </summary>
public sealed partial class WarframeSetPartsImportJob(
    WarframeMarketClient client,
    VirtualEconomyIndexDbContext database,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptions<WarframeJobsOptions> options,
    TimeProvider timeProvider,
    ILogger<WarframeSetPartsImportJob> logger) : IBackgroundJob
{
    private const string SetSuffix = "_set";

    public string Name => nameof(WarframeSetPartsImportJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var settings = options.Value;
        if (!connectorOptions.Get(WarframeMarketConnector.StaticConnectorName).Enabled)
        {
            return JobStepResult.Completed(0, 0, "The connector is switched off.");
        }

        var stopAtUtc = timeProvider.GetUtcNow().UtcDateTime.AddSeconds(settings.SecondsPerStep);
        var position = int.TryParse(context.SavedState, NumberStyles.None, CultureInfo.InvariantCulture, out var saved) ? saved : 0;
        int stored = 0, failed = 0;
        do
        {
            var set = await database.Set<ItemVariant>().AsNoTracking()
                .Where(variant => variant.Identifier > position && variant.AttributesJson == null && variant.Item!.SourceKey.EndsWith(SetSuffix))
                .Where(variant => database.Set<Game>().Any(game => game.Identifier == variant.GameIdentifier && game.Slug == settings.GameSlug))
                .OrderBy(variant => variant.Identifier)
                .Select(variant => new { variant.Identifier, variant.Item!.SourceKey })
                .FirstOrDefaultAsync(cancellationToken);
            if (set is null)
            {
                if (position == 0 && !await database.Set<ItemVariant>().AnyAsync(variant => variant.Item!.SourceKey.EndsWith(SetSuffix), cancellationToken))
                {
                    throw new InvalidOperationException("The catalogue has no sets yet; the next call tries again.");
                }

                return JobStepResult.Completed(stored, failed, Summarise(stored, failed));
            }

            try
            {
                var parts = await client.GetSetPartsAsync(set.SourceKey, cancellationToken);
                if (parts.Count == 0)
                {
                    throw new HttpRequestException("The answer names no parts.");
                }

                var attributes = GameAttributeSerializer.Serialize(new WarframeVariant(Parts: parts));
                await database.Set<ItemVariant>().Where(variant => variant.Identifier == set.Identifier)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(variant => variant.AttributesJson, attributes), cancellationToken);
                stored++;
            }
            catch (Exception exception) when (exception is HttpRequestException or JsonException)
            {
                failed++;
                LogFailed(exception, set.SourceKey);
            }

            position = set.Identifier;
        }
        while (timeProvider.GetUtcNow().UtcDateTime < stopAtUtc);

        return JobStepResult.Continue(position.ToString(CultureInfo.InvariantCulture), stored, failed, null, Summarise(stored, failed));
    }

    private static string Summarise(int stored, int failed) =>
        string.Create(CultureInfo.InvariantCulture, $"{stored} sets with their parts stored, {failed} without an answer.");

    [LoggerMessage(Level = LogLevel.Warning, Message = "No answer about the parts of {SourceKey}.")]
    private partial void LogFailed(Exception exception, string sourceKey);
}
