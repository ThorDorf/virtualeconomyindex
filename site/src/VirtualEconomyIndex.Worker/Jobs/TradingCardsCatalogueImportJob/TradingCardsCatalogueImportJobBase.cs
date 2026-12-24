using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.Connectors.TcgCsv;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.ExchangeCatalogue;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.TradingCardsCatalogueImportJob;

/// <summary>
/// Creates and updates the cards of one card game the site follows from the snapshot of its <see cref="TcgCsvCardConnector"/>
/// (EXP-039, EXP-052): every set and every kind of sealed product is a category, every card or product an item and every finish or edition a variant. It sends no request of
/// its own.
/// </summary>
public abstract class TradingCardsCatalogueImportJobBase(
    string connectorName,
    VirtualEconomyIndexDbContext database,
    TcgCsvSnapshot snapshot,
    ExchangeCatalogueWriter writer,
    ITradingCardSetStore setStore,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<TradingCardsCatalogueImportJobOptions> options,
    TimeProvider timeProvider) : IBackgroundJob
{
    public abstract string Name { get; }

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var settings = options.Get(connectorName);
        if (!connectorOptions.Get(connectorName).Enabled)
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
        var followedKeys = followed.ToHashSet(StringComparer.Ordinal);
        var cardItems = TradingCardSelector.Select([.. cards.Where(card => !card.IsSealed)], followedKeys, today, settings, CreateNames, CreateAttributes);
        var sealedProducts = TradingCardSelector.SelectSealedProducts([.. cards.Where(card => card.IsSealed)], followedKeys, today, settings);

        // The cards come first, because the first items of a game get the longest history; the kinds of sealed products head the lists.
        List<ExchangeCatalogueItem> items = [.. cardItems, .. sealedProducts];
        var target = new ExchangeCatalogueTarget(
            settings.GameSlug,
            settings.ItemClassKey,
            [settings.MarketplaceSlug],
            [.. sealedProducts.Concat(cardItems).Select(item => item.CategoryName).Distinct(StringComparer.Ordinal)],
            settings.BatchSize,
            settings.PictureAddressPattern);

        // Rows written by an earlier step are followed now, so the list keeps its order only while the snapshot stays the same.
        var position = state is not null && state.ItemCount == items.Count ? state.Position : null;
        var result = await writer.WriteAsync(target, items, context with { SavedState = position }, cancellationToken);
        if (result.IsComplete && settings.CompleteSetsReleasedFrom is { } releasedFrom)
        {
            await setStore.SaveAsync(settings.GameSlug, TradingCardSetBuilder.Build(cards, releasedFrom, settings.FinishOrder, snapshot.ReadAtUtc), cancellationToken);
        }

        return result.IsComplete
            ? result
            : result with { SavedState = JsonSerializer.Serialize(new State(result.SavedState!, items.Count)) };
    }

    /// <summary>The shown name of every card, by its identifier at the source. All cards are given, because a name may depend on the others.</summary>
    protected abstract IReadOnlyDictionary<int, string> CreateNames(IReadOnlyCollection<TcgCsvCard> cards);

    /// <summary>The facts of a card its page shows (<c>items.attributes</c>).</summary>
    protected abstract IItemAttributes CreateAttributes(TcgCsvCard card);

    private sealed record State(string Position, int ItemCount);
}
