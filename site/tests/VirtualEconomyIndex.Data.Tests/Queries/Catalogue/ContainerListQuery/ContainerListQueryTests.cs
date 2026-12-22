using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Catalogue;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ContainerListQueryTests
{
    private const string GameSlug = "cs2";
    private const string KilowattSlug = "kilowatt-case";
    private const int DefaultPageSize = 50;

    private readonly DatabaseFixture fixture;

    public ContainerListQueryTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task ListHoldsThreeContainersAndKilowattCaseHasItsPriceAndValuation()
    {
        var list = await GetAsync(ContainerListSort.ReleasedOnDescending);

        Assert.NotNull(list);
        Assert.Equal(GameSlug, list.Game.Slug);
        Assert.Equal(3, list.TotalCount);
        Assert.Equal(3, list.Containers.Count);

        var kilowatt = Assert.Single(list.Containers, container => container.Slug == KilowattSlug);
        Assert.Equal("Kilowatt Case", kilowatt.ItemName);
        Assert.Equal(ContainerType.Case, kilowatt.ContainerType);
        Assert.Equal(new DateOnly(2025, 2, 6), kilowatt.ReleasedOn);
        Assert.Equal(ItemStatus.Active, kilowatt.Status);
        Assert.NotNull(kilowatt.ReferencePrice);
        Assert.Equal(0.90m, kilowatt.ReferencePrice.Amount);
        Assert.Equal("USD", kilowatt.ReferencePrice.CurrencyCode);
        Assert.Null(kilowatt.ReferencePrice.MarketplaceName);
        Assert.Null(kilowatt.ReferencePrice.MarketplaceSlug);
        Assert.Equal(DateTimeKind.Utc, kilowatt.ReferencePrice.ObservedAtUtc.Kind);
        Assert.True(kilowatt.TotalQuantity > 0);
        Assert.Equal(2.88m, kilowatt.ExpectedValue);
        Assert.Equal(3.39m, kilowatt.OpeningCost);
        Assert.Equal(0.8496m, kilowatt.ReturnRatio);
        Assert.Equal(new DateOnly(2027, 1, 1), kilowatt.ValuationDate);
        Assert.Equal(30, kilowatt.Sparkline.Count);
        Assert.Equal(kilowatt.Sparkline.OrderBy(point => point.Date).ToList(), kilowatt.Sparkline);
    }

    [Fact]
    public async Task ReleasedOnDescendingIsTheDefaultOrder()
    {
        var list = await GetAsync(ContainerListSort.ReleasedOnDescending);

        Assert.NotNull(list);
        Assert.Equal(
            list.Containers.Select(container => container.ReleasedOn).OrderByDescending(date => date).ToList(),
            list.Containers.Select(container => container.ReleasedOn).ToList());
        Assert.Equal(KilowattSlug, list.Containers[0].Slug);
    }

    [Fact]
    public async Task NameAscendingIsAscending()
    {
        var list = await GetAsync(ContainerListSort.NameAscending);

        Assert.NotNull(list);
        Assert.Equal(
            list.Containers.Select(container => container.ItemName).Order(StringComparer.Ordinal).ToList(),
            list.Containers.Select(container => container.ItemName).ToList());
    }

    [Fact]
    public async Task PriceDescendingIsDescending()
    {
        var list = await GetAsync(ContainerListSort.PriceDescending);

        Assert.NotNull(list);
        var prices = list.Containers.Select(container => container.ReferencePrice!.Amount).ToList();
        Assert.Equal(prices.OrderByDescending(price => price).ToList(), prices);
        Assert.Equal("operation-phoenix-weapon-case", list.Containers[0].Slug);
    }

    [Fact]
    public async Task ReturnRatioDescendingIsDescending()
    {
        var list = await GetAsync(ContainerListSort.ReturnRatioDescending);

        Assert.NotNull(list);
        var ratios = list.Containers.Select(container => container.ReturnRatio!.Value).ToList();
        Assert.Equal(3, ratios.Count);
        Assert.Equal(ratios.OrderByDescending(ratio => ratio).ToList(), ratios);
    }

    [Fact]
    public async Task PagingSplitsTheListAndKeepsTheTotal()
    {
        var first = await GetAsync(ContainerListSort.NameAscending, new PagedRequest(1, 2));
        var second = await GetAsync(ContainerListSort.NameAscending, new PagedRequest(2, 2));
        var beyond = await GetAsync(ContainerListSort.NameAscending, new PagedRequest(3, 2));

        Assert.NotNull(first);
        Assert.NotNull(second);
        Assert.NotNull(beyond);
        Assert.Equal(2, first.Containers.Count);
        Assert.Single(second.Containers);
        Assert.Empty(beyond.Containers);
        Assert.Equal(3, first.TotalCount);
        Assert.Equal(3, beyond.TotalCount);
    }

    [Fact]
    public async Task UnknownGameReturnsNull()
    {
        Assert.Null(await GetAsync(ContainerListSort.NameAscending, null, "no-such-game"));
    }

    [Fact]
    public async Task UncachedReadStaysWithinFourStatementsAndCachedReadRunsNone()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IContainerListQuery>();
        var request = new PagedRequest(1, DefaultPageSize);

        fixture.StatementCounter.Reset();
        var list = await query.GetAsync(GameSlug, ContainerListSort.ReturnRatioDescending, request, CancellationToken.None);
        var uncachedCount = fixture.StatementCounter.Count;

        fixture.StatementCounter.Reset();
        var cached = await query.GetAsync(GameSlug, ContainerListSort.ReturnRatioDescending, request, CancellationToken.None);

        Assert.NotNull(list);
        Assert.NotNull(cached);
        Assert.InRange(uncachedCount, 1, 4);
        Assert.Equal(list.TotalCount, cached.TotalCount);
        Assert.Equal(0, fixture.StatementCounter.Count);
    }

    [Fact]
    public async Task NewestValuationCanBeReadByPrimaryKey()
    {
        await using var context = fixture.CreateContext();

        await ExplainAssert.CanUseIndexAsync(
            context,
            "SELECT * FROM container_valuation_daily WHERE container_identifier = 1 ORDER BY valuation_date DESC LIMIT 1",
            "container_valuation_daily",
            "PRIMARY");
    }

    [Fact]
    public async Task QueryResolvesAfterRegistration()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();

        Assert.IsType<ContainerListQuery>(scope.ServiceProvider.GetRequiredService<IContainerListQuery>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>());
    }

    [Fact]
    public async Task Only_the_containers_of_the_asked_type_are_read_and_counted()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IContainerListQuery>();
        var page = new PagedRequest(1, DefaultPageSize);

        var cases = await query.GetAsync(GameSlug, ContainerType.Case, ContainerListSort.NameAscending, page, CancellationToken.None);
        var capsules = await query.GetAsync(GameSlug, ContainerType.Capsule, ContainerListSort.NameAscending, page, CancellationToken.None);

        Assert.NotEmpty(cases!.Containers);
        Assert.All(cases.Containers, container => Assert.Equal(ContainerType.Case, container.ContainerType));
        Assert.Equal(cases.Containers.Count, cases.TotalCount);
        Assert.All(capsules!.Containers, container => Assert.Equal(ContainerType.Capsule, container.ContainerType));
        Assert.Equal(capsules.Containers.Count, capsules.TotalCount);
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddContainerListQuery(fixture.SampleConfiguration));

    private async Task<ContainerListReadModel?> GetAsync(ContainerListSort sort, PagedRequest? page = null, string gameSlug = GameSlug)
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<IContainerListQuery>()
            .GetAsync(gameSlug, sort, page ?? new PagedRequest(1, DefaultPageSize), CancellationToken.None);
    }
}
