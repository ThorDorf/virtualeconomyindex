using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Pages.Tools.CaseExpectedValue;
using VirtualEconomyIndex.Worker.Jobs.ContainerValuationJob;

namespace VirtualEconomyIndex.Web.Features.Content.StoryShortCodes;

/// <summary>What opening one case costs and gives at today's prices, by the odds and rules of the case calculator.</summary>
/// <param name="Container">The case.</param>
/// <param name="Tiers">Its tiers with a published chance, in the order of the case page.</param>
/// <param name="CasePrice">The price of the case.</param>
/// <param name="KeyPrice">The price of the key.</param>
/// <param name="RareTierIndex">The place of the knives or gloves in <paramref name="Tiers"/>.</param>
/// <param name="RareFind">The middle knife or pair of gloves.</param>
/// <param name="OtherValue">What one opening adds on average besides the knives or gloves.</param>
public sealed record CaseOpeningFacts(
    ContainerPageReadModel Container,
    IReadOnlyList<ContainerTier> Tiers,
    decimal CasePrice,
    decimal KeyPrice,
    int RareTierIndex,
    ContainerFind RareFind,
    decimal OtherValue)
{
    public decimal OpeningCost => CasePrice + KeyPrice;

    /// <summary>How many openings it takes on average until the first knife or pair of gloves.</summary>
    public decimal OpeningsUntilRare => 1m / Tiers[RareTierIndex].Probability;

    public decimal CostUntilRare => OpeningsUntilRare * OpeningCost;

    /// <summary>What everything else that comes out on the way is worth.</summary>
    public decimal RefundUntilRare => OpeningsUntilRare * OtherValue;
}

/// <summary>Reads <see cref="CaseOpeningFacts"/>, once for each case of a text.</summary>
public sealed class CaseOpeningStory(IContainerPageQuery containerPageQuery, IOptions<ContainerValuationJobOptions> valuationOptions)
{
    private readonly Dictionary<string, CaseOpeningFacts?> known = new(StringComparer.Ordinal);

    /// <summary>The facts, or null when the case is unknown or too few of its contents have a price.</summary>
    public async Task<CaseOpeningFacts?> GetAsync(string gameSlug, string caseSlug, CancellationToken cancellationToken)
    {
        if (!known.TryGetValue(caseSlug, out var facts))
        {
            facts = await ReadAsync(gameSlug, caseSlug, cancellationToken);
            known[caseSlug] = facts;
        }

        return facts;
    }

    private async Task<CaseOpeningFacts?> ReadAsync(string gameSlug, string caseSlug, CancellationToken cancellationToken)
    {
        var container = await containerPageQuery.GetAsync(gameSlug, caseSlug, cancellationToken);
        if (container is not { ReferencePrice: { } casePrice }
            || GameAttributeSerializer.Deserialize<CounterStrike2ContainerAttributes>(container.Container.AttributesJson) is not { } attributes)
        {
            return null;
        }

        var options = valuationOptions.Value;
        var keyPrice = attributes.RequiresKey ? options.KeyPrice : 0m;
        var result = CaseExpectedValueCalculation.Calculate(
            container,
            attributes,
            casePrice.Amount + keyPrice,
            options.MinimumPricedSharePercent / 100m,
            options.MinimumPricedSharePercentPerRarity / 100m);
        var tiers = CaseExpectedValueCalculation.BuildTiers(container, attributes);
        var rareTierIndex = container.Tiers.Where(tier => tier.TierProbability is not null).ToList().FindIndex(tier => tier.Items.Any(item => item.IsSpecialItem));
        if (result?.ExpectedValue is not { } expectedValue || rareTierIndex < 0 || TypicalContainerOpenings.Median(tiers[rareTierIndex]) is not { } rareFind)
        {
            return null;
        }

        var rareItems = tiers[rareTierIndex].Items.Select(item => item.ItemIdentifier).ToHashSet();
        var rareValue = result.Contributions.Where(contribution => rareItems.Contains(contribution.ItemIdentifier)).Sum(contribution => contribution.Contribution);
        return new CaseOpeningFacts(container, tiers, casePrice.Amount, keyPrice, rareTierIndex, rareFind, expectedValue - rareValue);
    }
}
