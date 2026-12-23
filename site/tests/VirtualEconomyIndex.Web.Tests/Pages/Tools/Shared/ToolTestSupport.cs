using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Search;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Tests.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Tests.Pages.Items.Variant;
using VirtualEconomyIndex.Web.Tests.Pages.Methodology.Pages;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools;

/// <summary>What the tests of the tool page models share.</summary>
internal static class ToolTestSupport
{
    /// <summary>The services of a tool page, with cards that have no picture of an item.</summary>
    public static ToolPageContext Context(
        IGameListQuery games,
        IStringLocalizerFactory localizerFactory,
        IStringLocalizer<ToolShared> sharedLocalizer,
        IReadOnlyList<IToolDescriptor> descriptors,
        ToolsOptions? options = null)
    {
        var catalogue = new ToolCatalogue(descriptors);
        var cards = new ToolCards(
            catalogue,
            localizerFactory,
            new VariantTestSupport.FakeItemPageQuery(null),
            new FakeItemPictureColour(),
            sharedLocalizer,
            Options.Create(options ?? new ToolsOptions()));
        return new ToolPageContext(catalogue, games, localizerFactory, sharedLocalizer, new MethodologyTestSupport.FakeWebPageNodeBuilder(), cards);
    }

    /// <summary>Lets the cards and the strip of a page find nothing, instead of asking a database.</summary>
    public static void AddEmptyToolQueries(this IServiceCollection services)
    {
        services.RemoveAll<IItemPageQuery>();
        services.AddSingleton<IItemPageQuery>(new VariantTestSupport.FakeItemPageQuery(null));
        services.RemoveAll<IItemListQuery>();
        services.AddSingleton<IItemListQuery>(new FixedItemListQuery([]));
        services.RemoveAll<ISearchQuery>();
        services.AddSingleton<ISearchQuery>(new ToolTestSupport.EmptySearchQuery());
    }

    /// <summary>Runs every query anew.</summary>
    public sealed class NoCache : ICachedQuery
    {
        public Task<T?> GetOrCreateAsync<T>(
            string cacheKey, string policyName, IReadOnlyCollection<string> tags, Func<CancellationToken, Task<T?>> factory, CancellationToken cancellationToken)
            where T : class => factory(cancellationToken);
    }

    /// <summary>Finds nothing.</summary>
    public sealed class EmptySearchQuery : ISearchQuery
    {
        public Task<SearchReadModel> GetAsync(string text, string? gameSlug, SearchDocumentType? documentType, int limit, CancellationToken cancellationToken) =>
            Task.FromResult(new SearchReadModel(text, []));
    }
}
