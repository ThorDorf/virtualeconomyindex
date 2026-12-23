using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Search;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Search;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class SearchQueryTests
{
    private const string RedlineTitle = "AK-47 | Redline";

    private readonly DatabaseFixture fixture;

    public SearchQueryTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    [Theory]
    [InlineData("redline")]
    [InlineData("redl")]
    public async Task RedlineIsFoundFirstWithItsReferencePrice(string text)
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<ISearchQuery>();

        var result = await query.GetAsync(text, null, null, 10, CancellationToken.None);

        Assert.Equal(text, result.Text);
        var first = Assert.Single(result.Results, candidate => candidate.Title == RedlineTitle);
        Assert.Same(first, result.Results[0]);
        Assert.Equal(SearchDocumentType.Item, first.DocumentType);
        Assert.Equal("/cs2/items/ak-47-redline/", first.UrlPath);
        Assert.Equal("cs2", first.GameSlug);
        Assert.NotNull(first.ReferencePrice);
        Assert.Equal(31.65m, first.ReferencePrice.Amount);
        Assert.Equal(5.1495m, first.Change7DaysPercent);
    }

    [Theory]
    [InlineData("redline", 1)]
    [InlineData("AK redline", 1)]
    [InlineData("redlime", 2)]
    public void ResultsHoldEveryWordWhereOneDoes(string text, int expectedCount)
    {
        List<SearchResultRow> rows = [new() { Title = RedlineTitle }, new() { Title = "Needle", SearchText = "Old School RuneScape" }];

        Assert.Equal(expectedCount, SearchQuery.KeepCompleteMatches(rows, text).Count);
    }

    [Fact]
    public async Task TwoCharacterTextReturnsAkItems()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<ISearchQuery>();

        var result = await query.GetAsync("ak", null, null, 10, CancellationToken.None);

        Assert.Contains(result.Results, candidate => candidate.Title == RedlineTitle);
        Assert.Contains(result.Results, candidate => candidate.Title.StartsWith("AK-47", StringComparison.Ordinal) && candidate.IsPrefixMatch);
    }

    [Fact]
    public async Task KilowattReturnsTheCaseAndTheCollection()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<ISearchQuery>();

        var result = await query.GetAsync("kilowatt", null, null, 10, CancellationToken.None);

        var container = Assert.Single(result.Results, candidate => candidate.DocumentType == SearchDocumentType.Container);
        Assert.Equal("/cs2/cases/kilowatt-case/", container.UrlPath);
        Assert.Equal(0.90m, container.ReferencePrice?.Amount);
        var collection = Assert.Single(result.Results, candidate => candidate.DocumentType == SearchDocumentType.Collection);
        Assert.Equal("/cs2/collections/the-kilowatt-collection/", collection.UrlPath);
        Assert.Null(collection.ReferencePrice);
        Assert.Null(collection.Change7DaysPercent);
    }

    [Fact]
    public async Task DocumentTypeFilterReturnsOnlyTheCase()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<ISearchQuery>();

        var result = await query.GetAsync("kilowatt", null, SearchDocumentType.Container, 10, CancellationToken.None);

        var only = Assert.Single(result.Results);
        Assert.Equal(SearchDocumentType.Container, only.DocumentType);
    }

    [Fact]
    public async Task GameFilterKeepsOnlyDocumentsOfThatGame()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<ISearchQuery>();

        var known = await query.GetAsync("kilowatt", "cs2", null, 10, CancellationToken.None);
        var unknown = await query.GetAsync("kilowatt", "no-such-game", null, 10, CancellationToken.None);

        Assert.NotEmpty(known.Results);
        Assert.All(known.Results, candidate => Assert.Equal("cs2", candidate.GameSlug));
        Assert.Empty(unknown.Results);
    }

    [Fact]
    public async Task LimitCapsTheNumberOfResults()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<ISearchQuery>();

        var result = await query.GetAsync("ak", null, null, 1, CancellationToken.None);

        Assert.Single(result.Results);
    }

    [Theory]
    [InlineData("a")]
    [InlineData("  a  ")]
    [InlineData("")]
    public async Task TooShortTextReturnsNothingWithoutAStatement(string text)
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<ISearchQuery>();

        fixture.StatementCounter.Reset();
        var result = await query.GetAsync(text, null, null, 10, CancellationToken.None);

        Assert.Empty(result.Results);
        Assert.Equal(0, fixture.StatementCounter.Count);
    }

    [Fact]
    public async Task TooLongTextReturnsNothingWithoutAStatement()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<ISearchQuery>();

        fixture.StatementCounter.Reset();
        var result = await query.GetAsync(new string('a', 81), null, null, 10, CancellationToken.None);

        Assert.Empty(result.Results);
        Assert.Equal(0, fixture.StatementCounter.Count);
    }

    [Theory]
    [InlineData("%")]
    [InlineData("%%")]
    [InlineData("__")]
    [InlineData("\\")]
    [InlineData("\\%")]
    public async Task WildcardCharactersAreMatchedLiterallyAndNeverMatchEveryRow(string text)
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<ISearchQuery>();

        var result = await query.GetAsync(text, null, null, 50, CancellationToken.None);

        Assert.Empty(result.Results);
    }

    [Fact]
    public async Task AHiddenPageIsNotFound()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<ISearchQuery>();

        var result = await query.GetAsync("Lil' Ava", null, null, 50, CancellationToken.None);

        Assert.DoesNotContain(result.Results, candidate => candidate.UrlPath == "/cs2/items/charm-lil-ava/");
    }

    [Theory]
    [InlineData("redline", null, null)]
    [InlineData("ak", "cs2", null)]
    [InlineData("kilowatt", null, SearchDocumentType.Container)]
    [InlineData("nothing-matches-this", null, null)]
    public async Task EachSearchUsesAtMostThreeStatements(string text, string? gameSlug, SearchDocumentType? documentType)
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<ISearchQuery>();

        fixture.StatementCounter.Reset();
        await query.GetAsync(text, gameSlug, documentType, 20, CancellationToken.None);

        Assert.True(fixture.StatementCounter.Count <= 3, $"{text} used {fixture.StatementCounter.Count} statements.");
    }

    [Fact]
    public async Task FullTextLookupUsesTheFullTextIndex()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();

        await ExplainAssert.CanUseIndexAsync(
            context,
            "SELECT identifier FROM search_documents WHERE MATCH(title, search_text) AGAINST ('redline' IN NATURAL LANGUAGE MODE)",
            "search_documents",
            "ft_search_documents_title_search_text");
    }

    [Fact]
    public async Task InvalidLimitThrows()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<ISearchQuery>();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => query.GetAsync("redline", null, null, 0, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => query.GetAsync("redline", null, null, 51, CancellationToken.None));
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddSearchQuery(fixture.SampleConfiguration));
}
