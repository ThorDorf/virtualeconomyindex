using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Pages.Containers.Contents;

/// <summary>
/// The sentence that says how much of a case has a price: the share of all openings, and the rarity with the fewest prices
/// unless every one is complete. The case page and the calculator print the same sentence.
/// </summary>
public sealed class PricedCoverageText(IDisplayFormatter formatter, IStringLocalizer<PricedCoverageText> text)
{
    private const decimal PercentFactor = 100m;
    private const decimal ShownSteps = 10m;

    /// <param name="container">The case; <paramref name="pricedTierShares"/> follows its rarities with known odds.</param>
    /// <param name="pricedContentShare">The priced share of all openings, 0 to 1.</param>
    /// <param name="pricedTierShares">The priced share of every rarity, or null when it is not known.</param>
    public string Build(ContainerPageReadModel container, decimal pricedContentShare, IReadOnlyList<decimal>? pricedTierShares)
    {
        ArgumentNullException.ThrowIfNull(container);

        var overall = Format(pricedContentShare);
        if (pricedTierShares is null || pricedTierShares.All(share => share >= 1m))
        {
            return text["Coverage", overall].Value;
        }

        var (rarityName, lowestShare) = container.Tiers
            .Where(tier => tier.TierProbability is not null)
            .Zip(pricedTierShares, (tier, share) => (tier.RarityName, share))
            .MinBy(tier => tier.share);
        return text["CoverageWithRarity", overall, rarityName, Format(lowestShare)].Value;
    }

    /// <summary>Rounded down, so that contents with a missing price never read as 100 percent.</summary>
    private string Format(decimal share) =>
        formatter.FormatSharePercent(Math.Floor(share * PercentFactor * ShownSteps) / ShownSteps);
}
