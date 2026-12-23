using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;
using VirtualEconomyIndex.Web.Seo.Routing;
using VirtualEconomyIndex.Web.Tests.Features.Content.Validation;
using VirtualEconomyIndex.Web.Tests.Pages.Games.Hub;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes;

public sealed class InlineShortCodesRegistrationTests
{
    /// <summary>Names of <c>Content:ShortCodes:KnownNames</c> that are not inline value codes of this task.</summary>
    private static readonly string[] OtherNames = ["statistic", "chart", "table", "items", "figure", "cookie-register", "user-agent"];

    private sealed class FixedLinkBuilder : IOutboundMarketplaceLinkBuilder
    {
        public OutboundMarketplaceLink Build(string marketplaceSlug, string? itemSlug, string? variantSlug, AffiliatePlacement placement) =>
            new("/go/", false, "noopener", null);
    }

    private sealed class FakeStatTrakPriceQuery : IStatTrakPriceQuery
    {
        public Task<IReadOnlyList<StatTrakPriceReadModel>> GetAsync(string gameSlug, int minimumMarketplaceCount, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<StatTrakPriceReadModel>>([]);
    }

    private sealed class FakeItemPriceListQuery : IItemPriceListQuery
    {
        public Task<ItemPriceListReadModel?> GetAsync(ItemPriceListRequest request, CancellationToken cancellationToken) => Task.FromResult<ItemPriceListReadModel?>(null);
    }

    private static ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<TimeProvider>(Clock);
        services.AddSingleton<IDisplayFormatter>(Formatter);
        services.AddSingleton<IGameSlugCache, FakeGameSlugCache>();
        services.AddSingleton<IItemPageQuery>(new FakeItemPageQuery(null));
        services.AddSingleton<IVariantPageQuery>(new FakeVariantPageQuery(null));
        services.AddSingleton<IContainerPageQuery>(new FakeContainerPageQuery(null));
        services.AddSingleton<IIndexPageQuery>(new FakeIndexPageQuery(null));
        services.AddSingleton<IMarketplacePageQuery>(new FakeMarketplacePageQuery(null));
        services.AddSingleton<IGameMarketplacesQuery>(new FakeGameMarketplacesQuery(0));
        services.AddSingleton<IGameListQuery>(new FixedGameListQuery());
        services.AddSingleton<IGameHubQuery>(new FakeGameHubQuery(null));
        services.AddSingleton<IMarketCapitalisationQuery>(new FakeMarketCapitalisationQuery(null));
        services.AddSingleton<IOutboundMarketplaceLinkBuilder>(new FixedLinkBuilder());
        services.AddSingleton<IStatTrakPriceQuery>(new FakeStatTrakPriceQuery());
        services.AddSingleton<IItemPriceListQuery>(new FakeItemPriceListQuery());
        services.AddItemPriceLists(new ConfigurationBuilder().Build());
        services.AddContentInlineShortCodes(new ConfigurationBuilder().Build());
        return services.BuildServiceProvider(validateScopes: true);
    }

    [Fact]
    public void Every_inline_code_name_except_statistic_has_exactly_one_resolver()
    {
        var inlineNames = ShortCodeConfigurationReader.ReadRepositoryKnownNames().Except(OtherNames).ToList();
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var resolvers = scope.ServiceProvider.GetServices<IShortCodeResolver>().ToList();

        Assert.NotEmpty(inlineNames);
        foreach (var name in inlineNames)
        {
            var invocation = Invocation(name);
            Assert.Single(resolvers, resolver => resolver.CanResolve(invocation));
        }
    }

    [Fact]
    public void No_resolver_answers_for_a_name_of_another_task()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var resolvers = scope.ServiceProvider.GetServices<IShortCodeResolver>().ToList();

        foreach (var name in OtherNames)
        {
            Assert.DoesNotContain(resolvers, resolver => resolver.CanResolve(Invocation(name)));
        }
    }

    [Fact]
    public void The_configuration_fragment_binds_to_the_defaults()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Configuration", "Web.ContentInlineShortCodes.json");
        var configuration = new ConfigurationBuilder().AddJsonFile(path).Build();

        var options = configuration.GetSection(InlineShortCodeOptions.SectionName).Get<InlineShortCodeOptions>();

        Assert.NotNull(options);
        Assert.Equal("cs2", options.GameSlug);
        Assert.Null(options.KeyPriceContainerSlug);
        Assert.Equal(new DateOnly(2026, 12, 20), options.FirstObservationDate);
    }
}
