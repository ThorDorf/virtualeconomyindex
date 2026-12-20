using System.Net;
using System.Text.Json;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Pages.Tools.Shared.ItemSuggestions;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools.ItemSuggestions;

public sealed class ToolItemSuggestionsEndpointTests
{
    private static readonly string[] SlugsOfNineItems = Enumerable.Range(1, 9).Select(number => "item-" + number).ToArray();

    private static (ToolItemSuggestionsApplicationFactory Factory, FakeSearchQuery Search) Create()
    {
        var documents = SlugsOfNineItems
            .Select(slug => FakeSearchQuery.Document(SearchDocumentType.Item, "Name " + slug, $"/cs2/items/{slug}/"))
            .Append(FakeSearchQuery.Document(SearchDocumentType.Container, "Fracture Case", "/cs2/cases/fracture-case/"))
            .Append(FakeSearchQuery.Document(SearchDocumentType.Content, "An article", "/cs2/guides/an-article/"))
            .ToList();
        var search = new FakeSearchQuery(documents);
        var itemPages = new FakeItemPageQuery(SlugsOfNineItems.ToDictionary(slug => slug, _ => "factory-new"));
        return (new ToolItemSuggestionsApplicationFactory(search, itemPages), search);
    }

    private static async Task<List<JsonElement>> ReadAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.EnumerateArray().Select(element => element.Clone()).ToList();
    }

    [Fact]
    public async Task Items_are_the_default_kind_and_at_most_eight_entries_are_returned()
    {
        var (factory, search) = Create();
        using var _ = factory;
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/cs2/tools/item-suggestions.json?q=item");
        var entries = await ReadAsync(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(8, entries.Count);
        Assert.Equal("item-1", entries[0].GetProperty("slug").GetString());
        Assert.Equal("Name item-1", entries[0].GetProperty("name").GetString());
        Assert.Equal("items", entries[0].GetProperty("kind").GetString());
        Assert.Equal(["slug", "name", "kind"], entries[0].EnumerateObject().Select(property => property.Name));
        var call = Assert.Single(search.Calls);
        Assert.Equal(("item", "cs2", SearchDocumentType.Item, 8), call);
    }

    [Fact]
    public async Task The_cases_kind_returns_only_containers_with_the_case_slug()
    {
        var (factory, search) = Create();
        using var _ = factory;
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/cs2/tools/item-suggestions.json?q=fracture&kind=cases");
        var entries = await ReadAsync(response);

        var entry = Assert.Single(entries);
        Assert.Equal("fracture-case", entry.GetProperty("slug").GetString());
        Assert.Equal("cases", entry.GetProperty("kind").GetString());
        Assert.Equal(SearchDocumentType.Container, Assert.Single(search.Calls).DocumentType);
    }

    [Fact]
    public async Task The_variants_kind_returns_the_item_slug_and_the_default_variant_slug_joined_by_a_dot()
    {
        var (factory, _) = Create();
        using var _ = factory;
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/cs2/tools/item-suggestions.json?q=item&kind=variants");
        var entries = await ReadAsync(response);

        Assert.Equal(8, entries.Count);
        Assert.Equal("item-1.factory-new", entries[0].GetProperty("slug").GetString());
        Assert.Equal("variants", entries[0].GetProperty("kind").GetString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("?q=a")]
    [InlineData("?q=%20a%20")]
    public async Task A_missing_or_one_character_text_gives_an_empty_list_without_a_search(string queryString)
    {
        var (factory, search) = Create();
        using var _ = factory;
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/cs2/tools/item-suggestions.json" + queryString);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("[]", await response.Content.ReadAsStringAsync());
        Assert.Empty(search.Calls);
    }

    [Fact]
    public async Task A_text_over_eighty_characters_gives_an_empty_list()
    {
        var (factory, search) = Create();
        using var _ = factory;
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/cs2/tools/item-suggestions.json?q=" + new string('a', 81));

        Assert.Equal("[]", await response.Content.ReadAsStringAsync());
        Assert.Empty(search.Calls);
    }

    [Fact]
    public async Task The_response_is_cacheable_not_indexed_and_sets_no_cookie()
    {
        var (factory, _) = Create();
        using var _ = factory;
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/cs2/tools/item-suggestions.json?q=item");

        Assert.Equal("public, max-age=300, s-maxage=300", response.Headers.CacheControl?.ToString());
        Assert.Equal("noindex", Assert.Single(response.Headers.GetValues("X-Robots-Tag")));
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task An_unknown_game_is_not_found()
    {
        var (factory, _) = Create();
        using var _ = factory;
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/unknown/tools/item-suggestions.json?q=item");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("/cs2/items/ak-47/", "ak-47")]
    [InlineData("/cs2/cases/fracture-case/", "fracture-case")]
    [InlineData("/cs2/", null)]
    [InlineData("/", null)]
    public void The_slug_is_the_third_segment_of_the_path(string urlPath, string? expected)
    {
        Assert.Equal(expected, ToolItemSuggestionsEndpointModule.ReadSlug(urlPath));
    }
}
