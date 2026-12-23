using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Search;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Features.PublicData.SearchSuggestions;
using VirtualEconomyIndex.Web.Tests.Components.Formatting;

namespace VirtualEconomyIndex.Web.Tests.Features.PublicData.SearchSuggestions;

public sealed class SearchSuggestionsMapperTests
{
    private const string ImageBaseUrl = "https://images.example.test/economy/image/";

    private static readonly DisplayFormatter Formatter = DisplayFormatterFactory.Create();

    private static readonly ItemImageUrlProvider ImageProvider = new(Options.Create(new ItemImageOptions
    {
        Mode = ItemImageMode.SteamHotLink,
        SteamBaseUrl = ImageBaseUrl,
        Sizes = [64, 128],
        SelfHostedBasePath = "/images/items/",
    }));

    private static SearchSuggestionsMapper CreateMapper() => new(ImageProvider, Formatter);

    [Fact]
    public void The_group_with_the_best_result_comes_first_and_index_results_are_left_out()
    {
        var results = new[]
        {
            Result(SearchDocumentType.Content, 1, "Redline guide", "/learn/redline-guide/"),
            Result(SearchDocumentType.Marketplace, 2, "Skinport", "/marketplaces/skinport/"),
            Result(SearchDocumentType.Index, 3, "Redline index", "/indexes/redline/"),
            Result(SearchDocumentType.Collection, 4, "Redline collection", "/cs2/collections/redline/"),
            Result(SearchDocumentType.Container, 5, "Redline case", "/cs2/cases/redline/"),
            Result(SearchDocumentType.Game, 7, "Counter-Strike 2", "/cs2/"),
            Result(SearchDocumentType.Item, 6, "AK-47 | Redline", "/cs2/items/ak-47-redline/"),
        };

        var response = CreateMapper().Map(results, 8);

        Assert.Equal(["articles", "marketplaces", "collections", "cases", "games", "items"], response.Groups.Select(group => group.Type));
        Assert.Equal("AK-47 | Redline", response.Groups[^1].Options.Single().Name);
    }

    [Fact]
    public void Empty_groups_are_left_out()
    {
        var response = CreateMapper().Map([Result(SearchDocumentType.Marketplace, 2, "Skinport", "/marketplaces/skinport/")], 8);

        Assert.Equal(["marketplaces"], response.Groups.Select(group => group.Type));
    }

    [Fact]
    public void Inside_a_group_the_query_order_is_kept()
    {
        var results = new[]
        {
            Result(SearchDocumentType.Item, 1, "Second in the query", "/cs2/items/second/"),
            Result(SearchDocumentType.Item, 2, "First in the query", "/cs2/items/first/"),
        };

        var options = CreateMapper().Map(results, 8).Groups.Single().Options;

        Assert.Equal(["Second in the query", "First in the query"], options.Select(option => option.Name));
    }

    [Fact]
    public void Never_more_options_than_the_maximum_are_returned_in_all_groups_together()
    {
        var results = new List<SearchResultReadModel>();
        for (var identifier = 1; identifier <= 6; identifier++)
        {
            results.Add(Result(SearchDocumentType.Item, identifier, $"Item {identifier}", $"/cs2/items/item-{identifier}/"));
            results.Add(Result(SearchDocumentType.Content, identifier + 100, $"Article {identifier}", $"/learn/article-{identifier}/"));
        }

        var response = CreateMapper().Map(results, 3);

        Assert.Equal(3, response.Groups.Sum(group => group.Options.Count));
        Assert.Equal(["items"], response.Groups.Select(group => group.Type));
    }

    [Fact]
    public void A_missing_image_key_and_a_missing_price_give_null_fields()
    {
        var option = CreateMapper().Map([Result(SearchDocumentType.Item, 1, "Plain", "/cs2/items/plain/")], 8).Groups.Single().Options.Single();

        Assert.Null(option.ImageUrl);
        Assert.Null(option.PriceText);
        Assert.Equal("/cs2/items/plain/", option.Url);
    }

    [Fact]
    public void The_picture_of_the_catalogue_goes_before_the_stored_file_name()
    {
        var result = Result(SearchDocumentType.Item, 1, "AK-47 | Redline", "/cs2/items/ak-47-redline/", imageFileName: "stored")
            with
        { ImageSourceUrl = "https://community.akamai.steamstatic.com/economy/image/catalogue" };

        var option = CreateMapper().Map([result], 8).Groups[0].Options[0];

        Assert.Equal(ImageBaseUrl + "catalogue/128fx96f", option.ImageUrl);
    }

    [Fact]
    public void The_image_address_comes_from_the_provider_at_128_pixels_and_the_price_from_the_formatter()
    {
        var result = Result(
            SearchDocumentType.Item,
            1,
            "AK-47 | Redline",
            "/cs2/items/ak-47-redline/",
            imageFileName: "economy/item-key",
            referencePrice: new PriceReadModel(31.2m, "USD", "Skinport", "skinport", new DateTime(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc)));

        var option = CreateMapper().Map([result], 8).Groups.Single().Options.Single();

        Assert.Equal(ImageBaseUrl + "economy/item-key/128fx96f", option.ImageUrl);
        Assert.Equal(Formatter.FormatPrice(31.2m, "USD"), option.PriceText);
    }

    [Theory]
    [InlineData("4.12", "up")]
    [InlineData("-2.5", "down")]
    [InlineData("0.04", "flat")]
    public void The_change_has_a_text_and_a_direction(string change, string direction)
    {
        var changePercent = decimal.Parse(change, System.Globalization.CultureInfo.InvariantCulture);
        var price = new PriceReadModel(31.2m, "USD", null, null, new DateTime(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc));
        var result = Result(SearchDocumentType.Item, 1, "AK-47 | Redline", "/cs2/items/ak-47-redline/", referencePrice: price) with { Change7DaysPercent = changePercent };

        var option = CreateMapper().Map([result], 8).Groups.Single().Options.Single();

        Assert.Equal(Formatter.FormatChangePercent(changePercent), option.ChangeText);
        Assert.Equal(direction, option.ChangeDirection);
    }

    [Fact]
    public void A_missing_change_gives_no_text_and_no_direction()
    {
        var price = new PriceReadModel(31.2m, "USD", null, null, new DateTime(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc));

        var option = CreateMapper().Map([Result(SearchDocumentType.Item, 1, "New", "/cs2/items/new/", referencePrice: price)], 8).Groups.Single().Options.Single();

        Assert.Null(option.ChangeText);
        Assert.Null(option.ChangeDirection);
    }

    [Fact]
    public void No_results_give_no_groups()
    {
        Assert.Empty(CreateMapper().Map([], 8).Groups);
    }

    private static SearchResultReadModel Result(
        SearchDocumentType documentType,
        int identifier,
        string title,
        string urlPath,
        string? imageFileName = null,
        PriceReadModel? referencePrice = null) =>
        new(documentType, identifier, title, urlPath, imageFileName, "cs2", false, referencePrice, null);
}
