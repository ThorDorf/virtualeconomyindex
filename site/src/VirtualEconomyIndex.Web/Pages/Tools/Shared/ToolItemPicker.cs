using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Search;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>Fills the strip of a tool with items of the game: the most valuable of a kind, or what a search finds.</summary>
public sealed class ToolItemPicker(
    IItemListQuery itemListQuery,
    ISearchQuery searchQuery,
    IDisplayFormatter formatter,
    IStringLocalizer<ToolShared> text,
    IOptions<ToolsOptions> options)
{
    /// <summary>The query string name of the chosen item.</summary>
    public const string ItemField = "item";

    /// <summary>The query string name of the kind of items the strip shows.</summary>
    public const string GroupField = "group";

    private const string GroupTextPrefix = "Group:";

    public async Task<ToolStrip> GetStripAsync(ToolItemChoice choice, IQueryCollection query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(choice);
        ArgumentNullException.ThrowIfNull(query);

        var search = query[ToolStripSearch.FieldName].ToString().Trim();
        var isSearch = search.Length is > 1 and <= ToolStripSearch.MaximumLength;
        var groups = choice.Groups ?? (options.Value.ItemGroups.TryGetValue(choice.GameSlug, out var configured) ? configured : []);
        var group = groups.FirstOrDefault(slug => slug == query[GroupField]) ?? (groups.Count > 0 ? groups[0] : null);
        IReadOnlyList<KeyValuePair<string, string>> kept = query.ContainsKey(GroupField) && group is not null ? [.. choice.Kept, new(GroupField, group)] : choice.Kept;

        var items = isSearch
            ? await SearchAsync(search, choice, kept, cancellationToken)
            : await ListAsync(group is ToolsOptions.EveryItem ? null : group, choice, kept, cancellationToken);
        IReadOnlyList<KeyValuePair<string, string>> chosen = choice.CurrentSlug is null ? [] : [new(ItemField, choice.CurrentSlug)];
        return new ToolStrip(
            text["StripLabel"].Value,
            items,
            [.. groups.Select(slug => new ChoiceItem(
                text[GroupTextPrefix + slug].Value,
                Address([.. chosen, .. choice.Kept, new(GroupField, slug)]),
                !isSearch && slug == group,
                "nofollow"))],
            new ToolStripSearch(text["SearchLabel"].Value, search, [.. chosen, .. kept]),
            $"{group}:{search}");
    }

    /// <summary>The slugs of the items with the highest value on the market that the tool has an answer for.</summary>
    public async Task<IReadOnlyList<string>> GetMostValuableAsync(ToolItemChoice choice, int count, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(choice);
        return [.. (await ReadAsync(choice, null, cancellationToken)).Take(count).Select(item => item.Slug)];
    }

    /// <summary>The query string of some fields.</summary>
    public static string Address(IEnumerable<KeyValuePair<string, string>> fields) =>
        QueryHelpers.AddQueryString(string.Empty, fields.Select(field => KeyValuePair.Create(field.Key, (string?)field.Value)));

    private async Task<IReadOnlyList<ToolStripItem>> ListAsync(string? category, ToolItemChoice choice, IReadOnlyList<KeyValuePair<string, string>> kept, CancellationToken cancellationToken)
    {
        var items = await ReadAsync(choice, category, cancellationToken);
        return [.. items.Select(item => Item(item.Slug, item.Name, item.ImageSourceUrl, item.ReferencePrice, choice, kept))];
    }

    private async Task<IEnumerable<ItemListItemReadModel>> ReadAsync(ToolItemChoice choice, string? category, CancellationToken cancellationToken)
    {
        var list = await itemListQuery.GetAsync(
            choice.GameSlug,
            category,
            choice.Filter ?? new ItemListFilter(null, null, null),
            ItemListSort.MarketCapitalisationDescending,
            new PagedRequest(1, options.Value.OfferedItems),
            cancellationToken);
        return (list?.Items ?? []).Where(item => item.ReferencePrice is not null);
    }

    private async Task<IReadOnlyList<ToolStripItem>> SearchAsync(string search, ToolItemChoice choice, IReadOnlyList<KeyValuePair<string, string>> kept, CancellationToken cancellationToken)
    {
        var found = await searchQuery.GetAsync(search, choice.GameSlug, null, options.Value.OfferedItems, cancellationToken);
        var priced = found.Results
            .Where(result => result.DocumentType is SearchDocumentType.Item or SearchDocumentType.Container && result.ReferencePrice is not null)
            .DistinctBy(SlugOf)
            .ToList();
        var answered = choice.Selection is { } selection ? await selection([.. priced.Select(SlugOf)], cancellationToken) : null;
        return [.. priced
            .Where(result => answered?.Contains(SlugOf(result)) ?? true)
            .Select(result => Item(SlugOf(result), result.Title, result.ImageSourceUrl, result.ReferencePrice, choice, kept))];

        static string SlugOf(SearchResultReadModel result) => result.UrlPath.TrimEnd('/').Split('/')[^1];
    }

    private ToolStripItem Item(string slug, string name, string? imageKey, PriceReadModel? price, ToolItemChoice choice, IReadOnlyList<KeyValuePair<string, string>> kept) => new(
        slug,
        name,
        Address([new(ItemField, slug), .. kept]),
        imageKey,
        price is null ? null : formatter.PricesAreConvertible ? formatter.FormatPrice(price.Amount) : formatter.FormatCompactPrice(price.Amount),
        slug == choice.CurrentSlug);
}
