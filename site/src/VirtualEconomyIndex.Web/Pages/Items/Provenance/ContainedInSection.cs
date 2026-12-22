using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.RarityBadge;
using VirtualEconomyIndex.Web.Pages.Containers.Case;
using VirtualEconomyIndex.Web.Pages.Containers.Contents;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.Provenance;

/// <summary>
/// "Contained in" (task WEB-022 step 2): the cases, capsules and collections an item belongs to. A probability is a fact with
/// its methodology link, never a reason to open a case (decision POS-5).
/// </summary>
public sealed class ContainedInSection(
    ItemChanceFormatter chanceFormatter,
    IOptions<ItemsProvenanceOptions> options,
    IStringLocalizer<ContainedInSection> text) : IPageSection<ItemPageContext>
{
    public int Order => 900;

    public string PartialPath => "~/Pages/Items/Provenance/_ContainedIn.cshtml";

    public ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var item = context.Item;
        var gameSlug = item.Game.Slug;
        var containers = item.Containers.Select(container => new ContainedInRow(
            container.Name,
            container.IsPageServed ? CasePageBodyBuilder.CasePath(gameSlug, container.Slug) : null,
            text[container.ContainerType.ToString()].Value,
            container.RarityName,
            ItemPageBodyBuilder.ParseRarity(container.RarityName),
            container.DropProbability is { } probability ? chanceFormatter.Format(probability) : null));
        var collections = item.Collections.Select(collection => new ContainedInRow(
            collection.Name,
            collection.IsPageServed ? $"/{gameSlug}/collections/{collection.Slug}/" : null,
            text["Collection"].Value,
            item.Item.RarityName,
            ItemPageBodyBuilder.ParseRarity(item.Item.RarityName),
            null));

        var rows = containers.Concat(collections).ToList();
        return ValueTask.FromResult<object?>(rows.Count == 0
            ? null
            : new ContainedInModel(
                item.Item.Name,
                rows,
                rows.Any(row => row.ChanceText is not null) ? options.Value.ProbabilityMethodologyPath : null));
    }
}

/// <summary>The model of <c>_ContainedIn.cshtml</c>; <see cref="MethodologyPath"/> is null when no row has a probability.</summary>
public sealed record ContainedInModel(string ItemName, IReadOnlyList<ContainedInRow> Rows, string? MethodologyPath);

/// <summary>One container or collection; <see cref="Path"/> is null when it has no page yet.</summary>
public sealed record ContainedInRow(string Name, string? Path, string Kind, string? RarityName, RarityGrade? Rarity, string? ChanceText);
