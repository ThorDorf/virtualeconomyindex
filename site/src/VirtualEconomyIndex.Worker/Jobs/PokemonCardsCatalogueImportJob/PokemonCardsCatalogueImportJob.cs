using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.Connectors.TcgCsv;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.ExchangeCatalogue;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.PokemonCardsCatalogueImportJob;

/// <summary>
/// Creates and updates the Pokémon cards the site follows from the snapshot of <see cref="TcgCsvConnector"/> (EXP-039): every
/// set is a category, every card an item and every finish a variant. It sends no request of its own.
/// </summary>
public sealed class PokemonCardsCatalogueImportJob(
    VirtualEconomyIndexDbContext database,
    TcgCsvSnapshot snapshot,
    ExchangeCatalogueWriter writer,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptions<PokemonCardsCatalogueImportJobOptions> options,
    TimeProvider timeProvider) : IBackgroundJob
{
    public string Name => nameof(PokemonCardsCatalogueImportJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var settings = options.Value;
        if (!connectorOptions.Get(TcgCsvConnector.StaticConnectorName).Enabled)
        {
            return JobStepResult.Completed(0, 0, "The connector is switched off.");
        }

        if (!snapshot.Exists)
        {
            return JobStepResult.Completed(0, 0, "The first price list is not read yet.");
        }

        var state = context.SavedState is null ? null : JsonSerializer.Deserialize<State>(context.SavedState);
        var followed = await database.Set<Item>()
            .Where(item => database.Set<Game>().Any(game => game.Identifier == item.GameIdentifier && game.Slug == settings.GameSlug))
            .Select(item => item.SourceKey)
            .ToListAsync(cancellationToken);
        var cards = new List<TcgCsvCard>();
        await foreach (var card in snapshot.ReadCardsAsync(cancellationToken))
        {
            cards.Add(card);
        }

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var items = PokemonCardSelector.Select(cards, followed.ToHashSet(StringComparer.Ordinal), today, settings);
        var target = new ExchangeCatalogueTarget(
            settings.GameSlug,
            settings.ItemClassKey,
            [settings.MarketplaceSlug],
            [.. items.Select(item => item.CategoryName).Distinct(StringComparer.Ordinal)],
            settings.BatchSize);

        // Rows written by an earlier step are followed now, so the list keeps its order only while the snapshot stays the same.
        var position = state is not null && state.ItemCount == items.Count ? state.Position : null;
        var result = await writer.WriteAsync(target, items, context with { SavedState = position }, cancellationToken);
        return result.IsComplete
            ? result
            : result with { SavedState = JsonSerializer.Serialize(new State(result.SavedState!, items.Count)) };
    }

    private sealed record State(string Position, int ItemCount);
}
