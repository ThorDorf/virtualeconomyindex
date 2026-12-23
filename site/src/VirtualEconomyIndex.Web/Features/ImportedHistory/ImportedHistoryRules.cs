using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Features.ImportedHistory;

/// <summary>What the source of a game's older prices allows (docs/expansion/sources/hypixel-skyblock.md holds the first permission of this kind).</summary>
public sealed class ImportedHistoryRules(IOptions<ImportedHistoryOptions> options)
{
    public IEnumerable<KeyValuePair<string, ImportedHistoryCredit>> Credits => options.Value.OwnPagesOnly;

    public ImportedHistoryCredit? CreditOf(string gameSlug) => options.Value.OwnPagesOnly.TryGetValue(gameSlug, out var credit) ? credit : null;

    /// <summary>The points that may leave our own pages: all of them, or only those of our own archive.</summary>
    public IEnumerable<PriceHistoryPointReadModel> Shareable(string gameSlug, IReadOnlyList<PriceHistoryPointReadModel>? points) =>
        (points ?? []).Where(point => !point.IsImported || CreditOf(gameSlug) is null);
}
