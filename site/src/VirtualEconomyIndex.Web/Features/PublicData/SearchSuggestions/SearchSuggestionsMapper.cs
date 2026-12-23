using VirtualEconomyIndex.Data.Queries.Search;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Features.PublicData.SearchSuggestions;

/// <summary>
/// Groups the ranked search results into the suggestion groups <c>games</c>, <c>lists</c>, <c>items</c>, <c>cases</c>, <c>collections</c>,
/// <c>marketplaces</c> and <c>articles</c>. The group with the best result comes first, so "kilowatt" starts with the case. Search documents of type <see cref="SearchDocumentType.Content"/> (articles and
/// glossary terms) go into <c>articles</c>. Index documents have no group in the task and are left out. Empty groups are
/// left out, and the query's order is kept inside a group.
/// </summary>
public sealed class SearchSuggestionsMapper(IItemImageUrlProvider imageUrlProvider, IItemPictureColour pictureColour, IDisplayFormatter displayFormatter)
{
    /// <summary>The width of the suggestion image in pixels, twice its largest printed width (a configured size of <c>Images:Sizes</c>).</summary>
    public const int ImageWidthPixels = 256;

    private static readonly (SearchDocumentType DocumentType, string GroupType)[] GroupTypes =
    [
        (SearchDocumentType.Game, "games"),
        (SearchDocumentType.ItemList, "lists"),
        (SearchDocumentType.Item, "items"),
        (SearchDocumentType.Container, "cases"),
        (SearchDocumentType.Collection, "collections"),
        (SearchDocumentType.Marketplace, "marketplaces"),
        (SearchDocumentType.Content, "articles"),
    ];

    /// <summary>An empty response: <c>{ "groups": [] }</c>.</summary>
    public static SearchSuggestionsResponse Empty { get; } = new([]);

    public SearchSuggestionsResponse Map(IEnumerable<SearchResultReadModel> results, IReadOnlyDictionary<string, string> gameNames, int maximumOptions)
    {
        ArgumentNullException.ThrowIfNull(results);
        ArgumentNullException.ThrowIfNull(gameNames);

        var resultList = results.ToList();
        var groups = new List<SearchSuggestionGroup>();
        var remaining = maximumOptions;
        foreach (var (documentType, groupType) in GroupTypes.OrderBy(group => FirstPosition(resultList, group.DocumentType)))
        {
            if (remaining <= 0)
            {
                break;
            }

            var options = resultList
                .Where(result => result.DocumentType == documentType)
                .Take(remaining)
                .Select(result => ToOption(result, gameNames))
                .ToList();
            if (options.Count == 0)
            {
                continue;
            }

            groups.Add(new SearchSuggestionGroup(groupType, options));
            remaining -= options.Count;
        }

        return new SearchSuggestionsResponse(groups);
    }

    private static int FirstPosition(List<SearchResultReadModel> results, SearchDocumentType documentType)
    {
        var position = results.FindIndex(result => result.DocumentType == documentType);
        return position < 0 ? int.MaxValue : position;
    }

    private SearchSuggestionOption ToOption(SearchResultReadModel result, IReadOnlyDictionary<string, string> gameNames)
    {
        var picture = result.ImageSourceUrl ?? result.ImageFileName;
        var direction = result.ReferencePrice is null ? null : DirectionName(displayFormatter.GetChangeDirection(result.Change7DaysPercent));
        return new(
            result.Title,
            result.UrlPath,
            imageUrlProvider.GetUrl(picture, ImageWidthPixels),
            result.ReferencePrice is null
                ? null
                : displayFormatter.FormatPrice(result.ReferencePrice.Amount, result.ReferencePrice.CurrencyCode),
            direction is null ? null : displayFormatter.FormatChangePercent(result.Change7DaysPercent),
            direction,
            result.GameSlug is null ? null : gameNames.GetValueOrDefault(result.GameSlug),
            picture is null ? null : ItemTintColour.AttributeValue(pictureColour.GetHueStep(picture)),
            pictureColour.IsFramed(picture));
    }

    private static string? DirectionName(ChangeDirection direction) => direction switch
    {
        ChangeDirection.Gain => "up",
        ChangeDirection.Loss => "down",
        ChangeDirection.Neutral => "flat",
        _ => null,
    };
}
