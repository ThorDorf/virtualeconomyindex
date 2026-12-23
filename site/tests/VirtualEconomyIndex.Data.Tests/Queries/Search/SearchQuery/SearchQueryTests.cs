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

    /// <summary>
    /// The catalogue of the live site: many items whose long search text repeats the letter pairs of "kilowatt case". Before
    /// the order looked at words, 50 of them stood above the case and it was cut off (live, 2026-12-23).
    /// </summary>
    [Theory]
    [InlineData("kilowatt case", "Kilowatt Case")]
    [InlineData("Kilowatt", "Kilowatt Case")]
    [InlineData("case kilowatt", "Kilowatt Case")]
    [InlineData("kilowatt case price", "Kilowatt Case")]
    [InlineData("killowatt case", "Kilowatt Case")]
    [InlineData("kilowatt collection", "The Kilowatt Collection")]
    [InlineData("ak47 redline", RedlineTitle)]
    [InlineData("ak 47 redline", RedlineTitle)]
    [InlineData("redlime", RedlineTitle)]
    [InlineData("titann holo", "Sticker | Titan (Holo) | Katowice 2014")]
    [InlineData("night", "\u2605 Gut Knife | Night")]
    [InlineData("titan holo", "Sticker | Titan (Holo) | Katowice 2014")]
    [InlineData("dreams and nightmares", "Dreams & Nightmares Case")]
    [InlineData("shadow case", "Shadow Case")]
    public async Task TheMeantPageComesFirstInALargeCatalogue(string text, string expectedTitle)
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
        await using var transaction = await context.Database.BeginTransactionAsync();
        await AddLargeCatalogueAsync(context);

        var result = await new SearchQuery(context).GetAsync(text, null, null, 50, CancellationToken.None);

        Assert.NotEmpty(result.Results);
        Assert.Equal(expectedTitle, result.Results[0].Title);
    }

    [Theory]
    [InlineData("kerambit", "\u2605 Karambit | Fade")]
    [InlineData("titann", "Sticker | Titan (Holo) | Katowice 2014")]
    [InlineData("awp asimov field tested", "AWP | Asiimov")]
    [InlineData("deagle blaze", "Desert Eagle | Blaze")]
    [InlineData("ft redline", RedlineTitle)]
    [InlineData("csmoney", null)]
    [InlineData("roblox", null)]
    public void AMisspeltTextKeepsOnlyTheTitlesItCanMean(string text, string? expectedTitle)
    {
        string[] titles = ["\u2605 Karambit | Fade", "Sticker | Gambit | Krakow 2017", "Sticker | Titan (Holo) | Katowice 2014", "Sticker | Votann", "AWP | Asiimov", "P90 | Asiimov", "Desert Eagle | Blaze", RedlineTitle, "Dirty Money", "Roadblock"];
        var rows = titles.Select(title => new SearchResultRow { Title = title, SearchText = title + " FieldTested" }).ToList();

        var kept = SimilarTitleRanking.Rank(rows, SearchText.Parse(text)).Select(row => row.Title);

        Assert.Equal(expectedTitle is null ? [] : [expectedTitle], kept);
    }

    [Theory]
    [InlineData("AK-47 | Redline", "AK47 Redline")]
    [InlineData("  lil' ava ", "lil ava")]
    [InlineData("Dreams & Nightmares", "Dreams Nightmares")]
    [InlineData("dreams and nightmares", "dreams nightmares")]
    [InlineData("Kilowatt Case prices", "Kilowatt Case")]
    [InlineData("stattrak ak", "ak")]
    [InlineData("deagle blaze", "desert eagle blaze")]
    [InlineData("and", "and")]
    [InlineData("\u2605", "")]
    public void PunctuationIsLeftOut(string text, string expected) => Assert.Equal(expected, SearchText.Parse(text).Value);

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

    [Theory]
    [InlineData("cs2 redline")]
    [InlineData("CS2 REDLINE")]
    [InlineData("redline cs2")]
    public async Task TheGameMayBeOneOfTheWords(string text)
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<ISearchQuery>();

        var result = await query.GetAsync(text, null, null, 10, CancellationToken.None);

        Assert.Equal(RedlineTitle, result.Results[0].Title);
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
    public async Task EachSearchUsesAtMostFourStatements(string text, string? gameSlug, SearchDocumentType? documentType)
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<ISearchQuery>();

        fixture.StatementCounter.Reset();
        await query.GetAsync(text, gameSlug, documentType, 20, CancellationToken.None);

        Assert.True(fixture.StatementCounter.Count <= 4, $"{text} used {fixture.StatementCounter.Count} statements.");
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

    private static async Task AddLargeCatalogueAsync(VirtualEconomyIndexDbContext context)
    {
        const string longText = "Rifle Weapon Classified Factory New Minimal Wear Field-Tested Well-Worn Battle-Scarred StatTrak Factory New StatTrak Field-Tested StatTrak Well-Worn StatTrak Battle-Scarred";
        string[] knives = ["Shadow Daggers", "Bowie Knife", "Falchion Knife", "Survival Knife", "Gut Knife", "Huntsman Knife"];
        string[] finishes = ["Case Hardened", "Lore", "Autotronic", "Bright Water", "Freehand", "Damascus Steel", "Ultraviolet", "Night", "Slaughter", "Crimson Web", "Forest DDPAT", "Blue Steel"];

        // Released by the content rule, so no page state is needed.
        var identifier = 900_000;
        foreach (var title in knives.SelectMany(knife => finishes.Select(finish => $"\u2605 {knife} | {finish}"))
            .Append("Sticker | Titan (Holo) | Katowice 2014")
            .Append("Dreams & Nightmares Case")
            .Append("Shadow Case")
            .Append("Shadow Case Key")
            .Append("Nightmare"))
        {
            context.Add(new SearchDocument
            {
                CreatedAtUtc = new DateTime(2026, 12, 23, 0, 0, 0, DateTimeKind.Utc),
                DocumentType = SearchDocumentType.Content,
                EntityIdentifier = identifier,
                Title = title,
                SearchText = longText,
                UrlPath = $"/learn/test-{identifier++}/",
                PopularityScore = 100,
            });
        }

        await context.SaveChangesAsync();
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddSearchQuery(fixture.SampleConfiguration));
}
