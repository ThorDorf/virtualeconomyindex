using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Features.Content.TableShortCodes;
using VirtualEconomyIndex.Web.Pages.Containers.Case;

namespace VirtualEconomyIndex.Web.Features.Content.StoryShortCodes;

/// <summary>
/// Blocks about opening cases: <c>{{case-story:knife:case}}</c>, what a knife costs from the case and from the market;
/// <c>{{case-story:key:case}}</c>, the case against its key; <c>{{case-story:wall:case:count}}</c>, everything that comes out;
/// <c>{{case-story:instead:case:count:item:item…}}</c>, the first of the items the same money buys; <c>{{case-story:board:count}}</c>, the cases that give back most.
/// </summary>
public sealed class CaseStoryShortCodeResolver(
    CaseOpeningStory story,
    StoryPanelFactory panels,
    IContainerListQuery containerListQuery,
    IOptions<TableShortCodeOptions> tableOptions) : IShortCodeResolver
{
    internal const int MaximumCount = 200;
    private const string WallPartialPath = "~/Pages/EditorialBlocks/Story/_CaseWall.cshtml";
    private const string BoardPartialPath = "~/Pages/EditorialBlocks/Story/_CaseBoard.cshtml";
    private const int CentsPerDollar = 100;

    /// <summary>The colour of the money side of a comparison whose picture is the case itself.</summary>
    private const int KeyTint = 7;

    /// <summary>The hue steps nearest to the colours the game gives its rarities.</summary>
    private static readonly Dictionary<string, int> RarityTints = new(StringComparer.Ordinal)
    {
        ["rarity_rare_weapon"] = 9,
        ["rarity_mythical_weapon"] = 10,
        ["rarity_legendary_weapon"] = 11,
        ["rarity_ancient_weapon"] = 1,
    };

    public bool CanResolve(ShortCodeInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        return string.Equals(invocation.Name, "case-story", StringComparison.Ordinal);
    }

    public async ValueTask<ShortCodeResult?> ResolveAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        ArgumentNullException.ThrowIfNull(context);
        var gameSlug = string.IsNullOrWhiteSpace(context.GameSlug) ? tableOptions.Value.GameSlug : context.GameSlug;
        if (invocation.Arguments is ["board", var length])
        {
            return TryReadCount(length, out var count) ? await BuildBoardAsync(gameSlug, count, cancellationToken) : null;
        }

        if (invocation.Arguments.Count < 2 || await story.GetAsync(gameSlug, invocation.Arguments[1], cancellationToken) is not { } facts)
        {
            return null;
        }

        return invocation.Arguments switch
        {
            ["knife", _] => await BuildKnifeAsync(gameSlug, facts, cancellationToken),
            ["key", _] => await BuildKeyAsync(gameSlug, facts, cancellationToken),
            ["wall", _, var count] when TryReadCount(count, out var openings) => BuildWall(gameSlug, facts, openings),
            ["instead", _, var count, ..] when TryReadCount(count, out var openings) =>
                await BuildInsteadAsync(gameSlug, facts.OpeningCost * openings, invocation.Arguments.Skip(3), cancellationToken),
            _ => null,
        };
    }

    internal static bool TryReadCount(string value, out int count) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out count) && count is > 0 and <= MaximumCount;

    private StoryPanel CasePanel(string gameSlug, CaseOpeningFacts facts, string label, decimal amount) => new(
        facts.Container.Container.ImageSourceUrl,
        panels.Tint(facts.Container.Container.ImageSourceUrl, gameSlug),
        label,
        null,
        panels.Money(amount),
        CasePageBodyBuilder.CasePath(gameSlug, facts.Container.Container.Slug));

    private async Task<BlockShortCodeResult?> BuildKnifeAsync(string gameSlug, CaseOpeningFacts facts, CancellationToken cancellationToken)
    {
        var knife = facts.Container.Tiers.SelectMany(tier => tier.Items).First(item => item.Identifier == facts.RareFind.ItemIdentifier);
        var panel = await panels.CreateAsync(gameSlug, knife.Slug, facts.RareFind.VariantIdentifier, facts.RareFind.Price, cancellationToken);
        return panel is null
            ? null
            : new BlockShortCodeResult(ItemStoryShortCodeResolver.PanelsPartialPath, StoryPanelFactory.Pair(
                CasePanel(gameSlug, facts, panels.Text("OpenUntilKnife"), facts.CostUntilRare),
                panel with { Label = panels.Text("BuyTheKnife"), Kind = null }));
    }

    private async Task<BlockShortCodeResult?> BuildKeyAsync(string gameSlug, CaseOpeningFacts facts, CancellationToken cancellationToken)
    {
        // The key has no page and mostly no market price: it is bought in the game, for the same price in every case.
        var key = facts.Container.Key is { } keyItem ? await panels.FindPictureAsync(gameSlug, keyItem.Slug, cancellationToken) : null;
        return key is null
            ? null
            : new BlockShortCodeResult(ItemStoryShortCodeResolver.PanelsPartialPath, StoryPanelFactory.Pair(
                CasePanel(gameSlug, facts, panels.Text("TheCase"), facts.CasePrice),
                new StoryPanel(key, KeyTint, panels.Text("TheKey"), null, panels.Money(facts.KeyPrice), null)));
    }

    private BlockShortCodeResult BuildWall(string gameSlug, CaseOpeningFacts facts, int openings)
    {
        var finds = TypicalContainerOpenings.Find(facts.Tiers, openings);
        var tiers = facts.Container.Tiers.Where(tier => tier.TierProbability is not null).ToList();
        var items = tiers.SelectMany(tier => tier.Items).DistinctBy(item => item.Identifier).ToDictionary(item => item.Identifier);
        var rows = finds
            .Select((tierFinds, index) => (Finds: tierFinds, Tier: tiers[index]))
            .Where(row => row.Finds.Count > 0)
            .OrderBy(row => row.Tier.TierProbability)
            .Select(row => new CaseWallRow(
                RarityTints.TryGetValue(row.Tier.RarityKey, out var tint) ? tint : null,
                panels.Text(row.Finds.Count == 1 ? "WallCountOne" : "WallCount", row.Finds.Count),
                panels.Text(row.Finds.Count == 1 ? "WallValueOne" : "WallValue", panels.Money(row.Finds.Sum(find => find.Price))),
                [.. row.Finds
                    .Select(find => (Find: find, Item: items[find.ItemIdentifier]))
                    .Where(entry => entry.Item.ImageSourceUrl is not null)
                    .Select(entry => new CaseWallFind(entry.Item.Name, entry.Item.ImageSourceUrl!, panels.Money(entry.Find.Price), ItemPath(gameSlug, entry.Item)))]))
            .ToList();
        return new BlockShortCodeResult(WallPartialPath, new CaseWallViewModel(
            rows,
            panels.Money(facts.OpeningCost * openings),
            panels.Money(finds.Sum(tierFinds => tierFinds.Sum(find => find.Price))),
            panels.Text("WallPaid"),
            panels.Text("WallReceived"),
            panels.Text("WallNote")));
    }

    private async Task<BlockShortCodeResult?> BuildInsteadAsync(string gameSlug, decimal budget, IEnumerable<string> choices, CancellationToken cancellationToken)
    {
        foreach (var choice in choices)
        {
            if (ItemReference.TryParse(choice, out var reference)
                && await panels.CreateAsync(gameSlug, reference, cancellationToken) is { } item
                && item.Price <= budget)
            {
                return new BlockShortCodeResult(ItemStoryShortCodeResolver.PanelsPartialPath, new StoryPanelsViewModel([item.Panel]));
            }
        }

        return null;
    }

    private async Task<BlockShortCodeResult?> BuildBoardAsync(string gameSlug, int count, CancellationToken cancellationToken)
    {
        var list = await containerListQuery.GetAsync(gameSlug, ContainerListSort.ReturnRatioDescending, new PagedRequest(1, CaseReturnsTableSource.ContainerPageSize), cancellationToken);
        var valued = (list?.Containers ?? []).Where(container => container.ContainerType == ContainerType.Case && container.ReturnRatio is not null).ToList();

        // The job leaves the last valuation of a case it can no longer value, so an old one is not shown among the current ones.
        var oldestDate = valued.Max(container => container.ValuationDate)?.AddDays(-tableOptions.Value.MaximumCaseValuationLagDays);
        var entries = valued
            .Where(container => container.ValuationDate >= oldestDate)
            .Take(count)
            .Select(container => new CaseBoardEntry(
                container.ItemName,
                container.ImageSourceUrl,
                panels.Tint(container.ImageSourceUrl, gameSlug),
                panels.Text("Cents", Math.Round(container.ReturnRatio!.Value * CentsPerDollar, 0, MidpointRounding.AwayFromZero)),
                CasePageBodyBuilder.CasePath(gameSlug, container.Slug)))
            .ToList();
        return entries.Count == 0 ? null : new BlockShortCodeResult(BoardPartialPath, new CaseBoardViewModel(entries, panels.Text("BoardNote")));
    }

    private static string ItemPath(string gameSlug, ContainerPageItemReadModel item) => $"/{gameSlug}/items/{item.Slug}/";
}
