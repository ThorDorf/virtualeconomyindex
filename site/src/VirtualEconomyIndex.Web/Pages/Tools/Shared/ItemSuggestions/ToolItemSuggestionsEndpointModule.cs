using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Search;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Features.RateLimiting;

namespace VirtualEconomyIndex.Web.Pages.Tools.Shared.ItemSuggestions;

/// <summary>
/// Maps <c>GET /{gameSlug:game}/tools/item-suggestions.json?q={text}&amp;kind={items|variants|cases}</c>, the suggestions behind
/// the item inputs of the tools. Public, identical for every visitor, never sets a cookie, never indexed, limited by the
/// <c>Search</c> rate limiter. Text outside the configured length gives an empty list with status 200. A kind that is not
/// known is answered as <c>items</c>.
/// </summary>
public sealed class ToolItemSuggestionsEndpointModule : IFeatureModule, IEndpointModule
{
    public const string Route = "/{gameSlug:game}/tools/item-suggestions.json";
    public const string ContentType = "application/json";

    private const int GameSegmentIndex = 0;
    private const int SlugSegmentIndex = 2;

    public static string BuildPath(string gameSlug) => $"/{gameSlug}/tools/item-suggestions.json";

    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddToolItemSuggestions(configuration);
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var maximumAgeSeconds = endpoints.ServiceProvider
            .GetRequiredService<IOptions<ToolItemSuggestionsOptions>>().Value.MaximumAgeSeconds;

        endpoints
            .MapGet(Route, GetAsync)
            .RequireRateLimiting(RateLimitingPolicyNames.Search)
            .CacheOutput(policy => policy
                .Expire(TimeSpan.FromSeconds(maximumAgeSeconds))
                .SetVaryByQuery("q", "kind"))
            .WithDisplayName("Tool item suggestions");
    }

    private static async Task<IResult> GetAsync(
        string gameSlug,
        [FromQuery(Name = "q")] string? text,
        [FromQuery(Name = "kind")] string? kindText,
        HttpContext context,
        ISearchQuery searchQuery,
        IItemPageQuery itemPageQuery,
        IOptions<ToolItemSuggestionsOptions> options,
        CancellationToken cancellationToken)
    {
        var settings = options.Value;
        context.Response.Headers.CacheControl = $"public, max-age={settings.MaximumAgeSeconds}, s-maxage={settings.MaximumAgeSeconds}";
        context.Response.Headers["X-Robots-Tag"] = "noindex";

        var trimmed = (text ?? string.Empty).Trim();
        if (trimmed.Length < settings.MinimumTextLength || trimmed.Length > settings.MaximumTextLength)
        {
            return Results.Json(Array.Empty<ToolItemSuggestion>(), SuggestionJson.Options, ContentType);
        }

        var kind = ToolItemSuggestionKind.TryParse(kindText, out var parsedKind) ? parsedKind : ToolItemSuggestionKind.Items;
        var documentType = kind == ToolItemSuggestionKind.Cases ? SearchDocumentType.Container : SearchDocumentType.Item;
        var result = await searchQuery.GetAsync(trimmed, gameSlug, documentType, settings.ResultLimit, cancellationToken);

        var suggestions = new List<ToolItemSuggestion>();
        foreach (var entry in result.Results.Where(entry => entry.DocumentType == documentType).Take(settings.ResultLimit))
        {
            var slug = ReadSlug(entry.UrlPath);
            if (slug is null)
            {
                continue;
            }

            if (kind == ToolItemSuggestionKind.Variants)
            {
                var page = await itemPageQuery.GetAsync(gameSlug, slug, cancellationToken);
                var variant = page is null
                    ? null
                    : page.Variants.FirstOrDefault(candidate => candidate.Identifier == page.DefaultVariantIdentifier)
                        ?? (page.Variants.Count > 0 ? page.Variants[0] : null);
                if (variant is null)
                {
                    continue;
                }

                slug = $"{slug}.{variant.Slug}";
            }

            suggestions.Add(new ToolItemSuggestion(slug, entry.Title, kind));
        }

        return Results.Json(suggestions, SuggestionJson.Options, ContentType);
    }

    /// <summary>The third segment of <c>/{game}/items/{slug}/</c> or <c>/{game}/cases/{slug}/</c>; <c>null</c> for any other shape.</summary>
    internal static string? ReadSlug(string urlPath)
    {
        var segments = urlPath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return segments.Length > SlugSegmentIndex && segments[GameSegmentIndex].Length > 0 ? segments[SlugSegmentIndex] : null;
    }
}
