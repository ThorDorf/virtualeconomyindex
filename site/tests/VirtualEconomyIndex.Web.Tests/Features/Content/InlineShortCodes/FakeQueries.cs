using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Web.Seo.Routing;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes;

internal sealed class FakeItemPageQuery(ItemPageReadModel? result) : IItemPageQuery
{
    public List<(string Game, string Item)> Calls { get; } = [];

    public Task<ItemPageReadModel?> GetAsync(string gameSlug, string itemSlug, CancellationToken cancellationToken)
    {
        Calls.Add((gameSlug, itemSlug));
        return Task.FromResult(itemSlug == "ak-47-redline" ? result : null);
    }
}

internal sealed class FakeVariantPageQuery(VariantPageReadModel? result) : IVariantPageQuery
{
    public Task<VariantPageReadModel?> GetAsync(string gameSlug, string itemSlug, string variantSlug, CancellationToken cancellationToken) =>
        Task.FromResult(itemSlug == "ak-47-redline" && variantSlug == "field-tested" ? result : null);
}

internal sealed class FakeContainerPageQuery(ContainerPageReadModel? result) : IContainerPageQuery
{
    public List<string> Requested { get; } = [];

    public Task<ContainerPageReadModel?> GetAsync(string gameSlug, string containerSlug, CancellationToken cancellationToken)
    {
        Requested.Add(containerSlug);
        return Task.FromResult(containerSlug == "kilowatt-case" ? result : null);
    }
}

internal sealed class FakeIndexPageQuery(IndexPageReadModel? result) : IIndexPageQuery
{
    public Task<IndexPageReadModel?> GetAsync(string indexSlug, CancellationToken cancellationToken) =>
        Task.FromResult(indexSlug == "cs2-100" ? result : null);
}

internal sealed class FakeMarketplacePageQuery(MarketplacePageReadModel? result) : IMarketplacePageQuery
{
    public Task<MarketplacePageReadModel?> GetAsync(string marketplaceSlug, CancellationToken cancellationToken) =>
        Task.FromResult(result is not null && result.Marketplace.Slug == marketplaceSlug ? result : null);
}

/// <summary>Two games that are sold on the same marketplaces.</summary>
internal sealed class FakeGameMarketplacesQuery(int count) : IGameMarketplacesQuery
{
    public Task<IReadOnlyList<GameMarketplacesReadModel>> GetAsync(CancellationToken cancellationToken)
    {
        GameMarketplaceReadModel[] places = [.. Enumerable.Range(0, count).Select(position =>
            new GameMarketplaceReadModel((short)position, "Name " + position, "name-" + position, 1, 0, 0m, DateTime.UnixEpoch))];
        return Task.FromResult<IReadOnlyList<GameMarketplacesReadModel>>([new("cs2", "Counter-Strike 2", places), new("rust", "Rust", places)]);
    }
}

internal sealed class FakeGameHubQuery(GameHubReadModel? result) : IGameHubQuery
{
    public Task<GameHubReadModel?> GetAsync(string gameSlug, CancellationToken cancellationToken) =>
        Task.FromResult(gameSlug == "cs2" ? result : null);
}

internal sealed class FakeMarketCapitalisationQuery(MarketCapitalisationReadModel? result) : IMarketCapitalisationQuery
{
    public (CapitalisationScopeType Scope, int Identifier)? Requested { get; private set; }

    public Task<MarketCapitalisationReadModel?> GetAsync(
        CapitalisationScopeType scopeType, int scopeIdentifier, DateTime fromUtc, DateTime toUtc, bool dailyClosesOnly, CancellationToken cancellationToken)
    {
        Requested = (scopeType, scopeIdentifier);
        return Task.FromResult(result);
    }
}

/// <summary>Guild Wars 2 is the only game whose prices are in its own currency.</summary>
internal sealed class FakeGameSlugCache : IGameSlugCache
{
    public bool Contains(string slug) => true;

    public string? GetCurrencyCode(string slug) => slug == "gw2" ? "GWCOPPER" : null;
}
