using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Search;
using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Web.Features.RateLimiting;
using VirtualEconomyIndex.Web.Seo.Caching.Headers;

namespace VirtualEconomyIndex.Web.Features.PublicData.SearchSuggestions;

/// <summary>
/// Maps <c>GET /search/suggestions.json?q=</c>, the suggestions the search box shows while the visitor types. A query of
/// 2 to 80 characters (after trimming) is searched; any other value gives <c>{ "groups": [] }</c> without a query. Limited by
/// the <c>Search</c> rate limiter, <c>Cache-Control: private, no-store</c>, no cookie read or set.
/// </summary>
public sealed class SearchSuggestionsEndpointModule : IFeatureModule, IEndpointModule
{
    public const string Path = "/search/suggestions.json";
    public const int MinimumTextLength = 2;
    public const int MaximumTextLength = 80;

    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSearchSuggestionsEndpoint(configuration);
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        endpoints
            .MapGet(Path, async (
                string? q,
                string? game,
                HttpContext context,
                ISearchQuery searchQuery,
                IGameListQuery gameListQuery,
                SearchSuggestionsMapper mapper,
                IOptions<SearchSuggestionsOptions> options,
                CancellationToken cancellationToken) =>
            {
                var maximumOptions = options.Value.MaximumOptions;
                var text = (q ?? string.Empty).Trim();
                var gameNames = (await gameListQuery.GetAsync(cancellationToken)).Games.ToDictionary(game => game.Slug, game => game.Name, StringComparer.Ordinal);
                var response = text.Length is < MinimumTextLength or > MaximumTextLength
                    ? SearchSuggestionsMapper.Empty
                    : mapper.Map(await searchQuery.GetOfGameFirstAsync(text, game, maximumOptions, cancellationToken), gameNames, maximumOptions);

                context.Response.Headers[HeaderNames.CacheControl] = CacheControlHeaderBuilder.PrivateNoStore;
                return Results.Json(response);
            })
            .RequireRateLimiting(RateLimitingPolicyNames.Search)
            .WithDisplayName("Search suggestions");
    }
}
