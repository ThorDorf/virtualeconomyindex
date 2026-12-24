using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Containers.Case;
using VirtualEconomyIndex.Web.Pages.Containers.Contents;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.Provenance;

/// <summary>
/// "Found in" (task WEB-022 steps 2 and 3): the cases, capsules and collections an item belongs to and the indexes that count
/// it, each as one picture to tap. A probability is a fact with its methodology link, never a reason to open a case (decision
/// POS-5).
/// </summary>
public sealed class ContainedInSection(
    ItemChanceFormatter chanceFormatter,
    IDisplayFormatter formatter,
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
                membership.IndexName,
                membership.IsPageServed ? $"/indexes/{membership.IndexSlug}/" : null,
                text["Weight", formatter.FormatSharePercent(membership.Weight * PercentFactor)].Value,
                null,
                IsIndex: true));

        var cards = containers.Concat(collections).Concat(indexes).ToList();
        return ValueTask.FromResult<object?>(cards.Count == 0
            ? null
            : new ContainedInModel(cards, item.Containers.Any(container => container.DropProbability is not null) ? options.Value.ProbabilityMethodologyPath : null));
    }
}

/// <summary>The model of <c>_ContainedIn.cshtml</c>; <see cref="MethodologyPath"/> is null when no card has a probability.</summary>
public sealed record ContainedInModel(IReadOnlyList<ContainedInCard> Cards, string? MethodologyPath);

/// <summary>One container, collection or index; <see cref="Path"/> is null when it has no page yet.</summary>
public sealed record ContainedInCard(string Name, string? Path, string Note, string? ImageKey, bool IsIndex = false);
