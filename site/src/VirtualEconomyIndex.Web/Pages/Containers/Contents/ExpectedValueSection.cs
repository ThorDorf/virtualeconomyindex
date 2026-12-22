using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Containers.Case;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Pages.Tools.CaseExpectedValue;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Worker.Jobs.ContainerValuationJob;

namespace VirtualEconomyIndex.Web.Pages.Containers.Contents;

/// <summary>
/// "Expected value" (task WEB-028 step 1): what one opening is worth on average next to what it costs, and what each item
/// adds. Facts only, no wording that invites to open a case (decision POS-5). The cost, expected value and return are the
/// stored valuation, the same figures as in the opening of the page; the chance and the items are calculated from the
/// current prices of the contents by the same rules.
/// </summary>
public sealed class ExpectedValueSection(
    IDisplayFormatter formatter,
    ItemChanceFormatter chanceFormatter,
    ToolCatalogue tools,
    IStringLocalizer<ExpectedValueSection> text,
    IOptions<CasePageOptions> options,
    IOptions<ContainerValuationJobOptions> valuationOptions) : IPageSection<CasePageContext>
{
    private const decimal PercentFactor = 100m;

    /// <summary>Directly under the contents that make up the value.</summary>
    public int Order => 350;

    public string PartialPath => "~/Pages/Containers/Contents/_ExpectedValue.cshtml";

    public ValueTask<object?> BuildModelAsync(CasePageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var container = context.Container;
        if (container.Valuation is not { } valuation)
        {
            return ValueTask.FromResult<object?>(null);
        }

        var attributes = GameAttributeSerializer.Deserialize<CounterStrike2ContainerAttributes>(container.Container.AttributesJson)
            ?? new CounterStrike2ContainerAttributes(0m, container.Key is not null);
        var keyPrice = attributes.RequiresKey
            ? container.Key?.ReferencePrice?.Amount ?? valuationOptions.Value.DefaultKeyPrice
            : 0m;

        // The case price that the stored cost was made of, so that the figures always add up.
        var casePrice = valuation.OpeningCost - keyPrice;
        var result = CaseExpectedValueCalculation.Calculate(
            container,
            attributes,
            valuation.OpeningCost,
            valuationOptions.Value.MinimumPricedSharePercent / PercentFactor,
            valuationOptions.Value.MinimumPricedSharePercentPerRarity / PercentFactor);

        return ValueTask.FromResult<object?>(new ExpectedValueModel(
            RequiresKey: attributes.RequiresKey,
            CasePriceText: casePrice > 0m ? formatter.FormatPrice(casePrice) : string.Empty,
            KeyPriceText: attributes.RequiresKey ? formatter.FormatPrice(keyPrice) : text["NoKeyNeeded"].Value,
            CostText: formatter.FormatPrice(valuation.OpeningCost),
            ExpectedValueText: formatter.FormatPrice(valuation.ExpectedValue),
            ReturnText: formatter.FormatChangePercent((valuation.ReturnRatio - 1m) * PercentFactor),
            ChanceOfProfitText: result?.ChanceOfProfit is { } chance ? chanceFormatter.Format(chance) : string.Empty,
            CoverageText: CoverageText(container, valuation, result),
            CalculatedAt: new DateTimeOffset(DateTime.SpecifyKind(valuation.CalculatedAtUtc, DateTimeKind.Utc)),
            MethodologyPath: options.Value.ExpectedValueMethodologyPath,
            CalculatorPath: CalculatorPath(container),
            Items: result?.ExpectedValue is null ? [] : BuildItems(container, result)));
    }

    /// <summary>The calculator with this case filled in, or null while no calculator is registered.</summary>
    private string? CalculatorPath(ContainerPageReadModel container) =>
        tools.Find(container.Game.Slug, CasePageOptions.CalculatorToolSlug) is null
            ? null
            : string.Format(CultureInfo.InvariantCulture, options.Value.CalculatorPathFormat, container.Game.Slug, container.Container.Slug);

    /// <summary>
    /// How much of the contents has a price: the share of all openings, as stored with the value, and the rarity with the
    /// fewest prices unless every one is complete.
    /// </summary>
    private string CoverageText(ContainerPageReadModel container, ContainerPageValuationReadModel valuation, CaseExpectedValueResult? result)
    {
        var overall = ShareText(valuation.PricedContentShare);
        if (result?.ExpectedValue is null)
        {
            return text["Coverage", overall].Value;
        }

        var (rarityName, share) = container.Tiers
            .Where(tier => tier.TierProbability is not null)
            .Zip(result.PricedTierShares, (tier, tierShare) => (tier.RarityName, tierShare))
            .MinBy(tier => tier.tierShare);
        return share >= 1m
            ? text["Coverage", overall].Value
            : text["CoverageWithRarity", overall, rarityName, ShareText(share)].Value;
    }

    /// <summary>Rounded down, so that contents with a missing price never read as 100 percent.</summary>
    private string ShareText(decimal share) =>
        formatter.FormatSharePercent(Math.Floor(share * PercentFactor * 10m) / 10m);

    /// <summary>Every item of a rarity with known odds, the one that adds most first; the rarities are in the contents above.</summary>
    private List<ExpectedValueItem> BuildItems(ContainerPageReadModel container, CaseExpectedValueResult result)
    {
        var contributions = result.Contributions.ToDictionary(contribution => contribution.ItemIdentifier);
        var total = result.Contributions.Sum(contribution => contribution.Contribution);

        return container.Tiers
            .Where(tier => tier.TierProbability is not null)
            .SelectMany(tier => tier.Items)
            .Select(item => ToItem(container.Game.Slug, item, contributions[item.Identifier], total))
            .OrderByDescending(item => item.Contribution ?? -1m)
            .ThenBy(item => item.Name, StringComparer.Ordinal)
            .ToList();
    }

    private ExpectedValueItem ToItem(string gameSlug, ContainerPageItemReadModel item, ContainerItemContribution contribution, decimal total)
    {
        var isPriced = contribution.Value is not null;
        return new ExpectedValueItem(
            item.Name,

            // An item without any price has no page (state Hidden), so it gets no link.
            item.LowestVariantPrice is null ? null : ItemPageBodyBuilder.ItemPath(gameSlug, item.Slug),
            item.ItemProbability is { } probability ? chanceFormatter.Format(probability) : null,
            contribution.Value,
            isPriced ? contribution.Contribution : null,
            isPriced && total > 0m ? contribution.Contribution / total * PercentFactor : null);
    }
}

/// <summary>The model of <c>_ExpectedValue.cshtml</c>; an empty text prints the missing value.</summary>
public sealed record ExpectedValueModel(
    bool RequiresKey,
    string CasePriceText,
    string KeyPriceText,
    string CostText,
    string ExpectedValueText,
    string ReturnText,
    string ChanceOfProfitText,
    string CoverageText,
    DateTimeOffset CalculatedAt,
    string MethodologyPath,
    string? CalculatorPath,
    IReadOnlyList<ExpectedValueItem> Items);

/// <summary>What one item adds; the amounts are null when it has no price, <see cref="Path"/> when it has no page.</summary>
public sealed record ExpectedValueItem(
    string Name,
    string? Path,
    string? ChanceText,
    decimal? AverageValue,
    decimal? Contribution,
    decimal? ContributionPercent);
