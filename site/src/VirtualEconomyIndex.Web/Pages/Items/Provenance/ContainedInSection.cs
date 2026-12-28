using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Calculators.FloatRange;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Containers.Case;
using VirtualEconomyIndex.Web.Pages.Containers.Contents;
using VirtualEconomyIndex.Web.Pages.Indexes;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Pages.Tools.TradeUpCalculator;

namespace VirtualEconomyIndex.Web.Pages.Items.Provenance;

/// <summary>
/// "Found in" (task WEB-022 steps 2 and 3): the cases, capsules and collections an item belongs to and the indexes that count
/// it, each as one picture to tap, and what a trade-up makes of it. A probability is a fact with its methodology link, never a reason to open a case (decision
/// POS-5).
/// </summary>
public sealed class ContainedInSection(
    ItemChanceFormatter chanceFormatter,
    IDisplayFormatter formatter,
    ToolCatalogue tools,
    IndexTexts indexTexts,
    IOptions<TradeUpCalculatorOptions> tradeUpOptions,
    IOptions<ItemsProvenanceOptions> options,
    IStringLocalizer<ContainedInSection> text) : IPageSection<ItemPageContext>
{
    private const decimal PercentFactor = 100m;

    public int Order => 900;

    public string PartialPath => "~/Pages/Items/Provenance/_ContainedIn.cshtml";

    public ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var item = context.Item;
        var gameSlug = item.Game.Slug;
        var containers = item.Containers.Select(container => new ContainedInCard(
            container.Name,
            container.IsPageServed ? CasePageBodyBuilder.CasePath(gameSlug, container.Slug) : null,
            container.DropProbability is { } probability
                ? text["Chance", chanceFormatter.Format(probability)].Value
                : text[container.ContainerType.ToString()].Value,
            container.ImageSourceUrl));

        // A collection has no picture of its own that can be shown here, so the most valuable item beside this one stands for it.
        var collectionPicture = item.Collections.Count == 1
            ? item.RelatedItems.Where(related => related.Group == ItemPageRelatedItemGroup.SameCollection).MaxBy(related => related.ReferencePrice?.Amount)?.ImageSourceUrl
            : null;
        var collections = item.Collections.Select(collection => new ContainedInCard(
            collection.Name,
            collection.IsPageServed ? $"/{gameSlug}/collections/{collection.Slug}/" : null,
            text["Collection"].Value,
            collectionPicture));

        // An index holds one version of an item; where it holds several, the largest weight stands for them.
        var indexes = item.IndexMemberships
            .GroupBy(membership => membership.IndexSlug, StringComparer.Ordinal)
            .Select(memberships => memberships.MaxBy(membership => membership.Weight)!)
            .Select(membership => new ContainedInCard(
                indexTexts.Title(membership.IndexSlug, membership.IndexName),
                membership.IsPageServed ? $"/indexes/{membership.IndexSlug}/" : null,
                text["Weight", formatter.FormatSharePercent(membership.Weight * PercentFactor)].Value,
                null,
                IsIndex: true));

        var cards = containers.Concat(collections).Concat(indexes).Concat(TradeUpCard(context) is { } tradeUp ? [tradeUp] : []).ToList();
        return ValueTask.FromResult<object?>(cards.Count == 0
            ? null
            : new ContainedInModel(cards, item.Containers.Any(container => container.DropProbability is not null) ? options.Value.ProbabilityMethodologyPath : null));
    }

    /// <summary>The calculator, opened with a contract full of this skin; the part after # is read by its script, so all items link to one address.</summary>
    private ContainedInCard? TradeUpCard(ItemPageContext context)
    {
        var item = context.Item;
        if (tools.Find(item.Game.Slug, TradeUpCalculatorToolDescriptor.Slug) is null)
        {
            return null;
        }

        var path = $"/{item.Game.Slug}/tools/{TradeUpCalculatorToolDescriptor.Slug}/";
        if (item.Containers.Any(container => container.IsSpecialItem))
        {
            return new ContainedInCard(text["TradeUp"].Value, path, text["TradeUpToThis"].Value, null);
        }

        // Only skins with a float in a collection go into a contract.
        var isCovert = item.Item.RarityName == ITradeUpContractQuery.CovertRarityName;
        if (item.Collections.Count == 0
            || !tradeUpOptions.Value.Rarities.Contains(item.Item.RarityName ?? string.Empty)
            // A Covert skin from a map belongs to no case with knives or gloves.
            || (isCovert && !item.Containers.Any(container => container.ContainerType is ContainerType.Case or ContainerType.Terminal))
            || context.SelectedVariant is not { } variant
            || GameAttributeSerializer.Deserialize<CounterStrike2ItemAttributes>(item.Item.AttributesJson) is not { MinimumFloat: { } minimum, MaximumFloat: { } maximum }
            || GameAttributeSerializer.Deserialize<CounterStrike2VariantAttributes>(variant.AttributesJson) is not { Exterior: { } exterior }
            || FloatRangeCalculator.GetIntervals(minimum, maximum).FirstOrDefault(interval => (int)interval.WearBand == (int)exterior) is not { } interval)
        {
            return null;
        }

        var middle = Math.Round((interval.LowerFloat + interval.UpperFloat) / 2m, 3);
        return new ContainedInCard(
            text["TradeUp"].Value,
            FormattableString.Invariant($"{path}#i1={item.Item.Slug}.{variant.Slug}:{middle}::{TradeUpOffers.InputCountOf(item.Item.RarityName!)}"),
            text[isCovert ? "TradeUpCovert" : "TradeUpFromThis"].Value,
            null);
    }
}

/// <summary>The model of <c>_ContainedIn.cshtml</c>; <see cref="MethodologyPath"/> is null when no card has a probability.</summary>
public sealed record ContainedInModel(IReadOnlyList<ContainedInCard> Cards, string? MethodologyPath);

/// <summary>One container, collection or index; <see cref="Path"/> is null when it has no page yet.</summary>
public sealed record ContainedInCard(string Name, string? Path, string Note, string? ImageKey, bool IsIndex = false);
