using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Api.Composition;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Api.Endpoints.Items;

/// <summary>
/// Games, items and daily closes (tasks API-010 and API-012, without keys and hourly history). Prices of single marketplaces
/// are not here: no marketplace has allowed passing them on (decision DATA-5).
/// </summary>
public sealed class ItemEndpointModule : IEndpointModule
{
    private const string UnknownItem = "There is no such item. GET /api/v1/games/{game}/items lists them.";

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        if (!endpoints.TryMapVersionOneGroup(out var group))
        {
            return;
        }

        group.MapGet("/games", GetGamesAsync).CacheOutput(QueryCachePolicyNames.ItemList);
        group.MapGet("/games/{gameSlug}/items", GetItemsAsync).CacheOutput(QueryCachePolicyNames.ItemList);
        group.MapGet("/games/{gameSlug}/items/{itemSlug}", GetItemAsync).CacheOutput(QueryCachePolicyNames.ItemList);
        group.MapGet("/games/{gameSlug}/items/{itemSlug}/variants/{variantSlug}/history", GetHistoryAsync).CacheOutput(QueryCachePolicyNames.ItemList).WithOpenLicence();
    }

    private static async Task<IResult> GetGamesAsync(IGameListQuery query, ApiAnswers answers, IOptions<ApiOptions> options, CancellationToken cancellationToken)
    {
        var games = (await query.GetAsync(cancellationToken)).Games;
        return answers.Prices(games
            .Where(game => game.NativeCurrencyCode is null && options.Value.GameSlugs.Contains(game.Slug))
            .Select(game => new GameAnswer(game.Slug, game.Name, answers.PageAddress($"/{game.Slug}/")))
            .ToList());
    }

    private static async Task<IResult> GetItemsAsync(
        string gameSlug,
        string? page,
        string? pageSize,
        IPublicPriceQuery query,
        ApiAnswers answers,
        IOptions<ApiOptions> options,
        CancellationToken cancellationToken)
    {
        // The product of the largest page number and the largest page size must fit in a whole number.
        var largestPage = int.MaxValue / options.Value.MaximumPageSize;
        if (!TryParseNumber(page, 1, largestPage, out var number) || !TryParseNumber(pageSize, options.Value.DefaultPageSize, options.Value.MaximumPageSize, out var size))
        {
            return ApiAnswers.BadRequest($"page must be a whole number from 1, and pageSize one from 1 to {options.Value.MaximumPageSize}.");
        }

        if (!options.Value.GameSlugs.Contains(gameSlug))
        {
            return UnknownGame();
        }

        var list = await query.GetItemsAsync(gameSlug, new PagedRequest(number, size), options.Value.MinimumMarketplaces, cancellationToken);
        var items = list.Items
            .Select(item => (Item: item, Version: item.Versions.Count > 0 ? item.Versions[0] : null))
            .Select(entry => new ListedItemAnswer(
                entry.Item.Slug,
                entry.Item.Name,
                answers.PageAddress(entry.Item.PagePath),
                entry.Version?.Slug,
                entry.Version?.Label,
                ToPrice(entry.Version)))
            .ToList();
        return answers.Page(items, number, size, list.TotalCount);
    }

    private static async Task<IResult> GetItemAsync(
        string gameSlug,
        string itemSlug,
        IPublicPriceQuery query,
        ApiAnswers answers,
        IOptions<ApiOptions> options,
        CancellationToken cancellationToken)
    {
        if (!options.Value.GameSlugs.Contains(gameSlug))
        {
            return UnknownGame();
        }

        var item = await query.GetItemAsync(gameSlug, itemSlug, options.Value.MinimumMarketplaces, cancellationToken);
        return item is null
            ? ApiAnswers.NotFound(UnknownItem)
            : answers.Prices(new ItemAnswer(
                item.Slug,
                item.Name,
                answers.PageAddress(item.PagePath),
                item.Versions.Select(version => new ItemVariantAnswer(version.Slug, version.Label, ToPrice(version))).ToList()));
    }

    private static async Task<IResult> GetHistoryAsync(
        string gameSlug,
        string itemSlug,
        string variantSlug,
        string? from,
        string? to,
        IPublicPriceQuery query,
        ApiAnswers answers,
        IOptions<ApiOptions> options,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        // Today has no close yet.
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        if (!ApiDateRange.TryParse(from, to, today.AddDays(-options.Value.ItemHistoryDays), today.AddDays(-1), out var range))
        {
            return ApiAnswers.BadRequest("from and to must be days such as 2026-12-01, and from must not be after to.");
        }

        if (!options.Value.GameSlugs.Contains(gameSlug))
        {
            return UnknownGame();
        }

        var item = await query.GetItemAsync(gameSlug, itemSlug, options.Value.MinimumMarketplaces, cancellationToken);
        if (item?.Versions.FirstOrDefault(candidate => candidate.Slug == variantSlug) is not { } version)
        {
            return ApiAnswers.NotFound(item is null ? UnknownItem : "The item has no such variant. The answer for the item lists them.");
        }

        var closes = await query.GetClosesAsync(version.VariantIdentifier, range.From, range.To, options.Value.MinimumMarketplaces, cancellationToken);
        return answers.Prices(new ItemHistoryAnswer(
            item.Slug,
            version.Slug,
            answers.PageAddress(item.PagePath),
            Day(range.From),
            Day(range.To),
            closes.Select(close => new DailyCloseAnswer(Day(close.Date), close.Close)).ToList()));
    }

    private static IResult UnknownGame() => ApiAnswers.NotFound("There are no figures for this game. GET /api/v1/games lists the games.");

    private static ReferencePriceAnswer? ToPrice(PublicVersionReadModel? version) => version is { Price: { } amount, CalculatedAtUtc: { } calculatedAtUtc }
        ? new ReferencePriceAnswer(amount, calculatedAtUtc, version.IsPriceCurrent, version.MarketplaceCount)
        : null;

    private static string Day(DateOnly day) => day.ToString(ApiDateRange.DateFormat, CultureInfo.InvariantCulture);

    private static bool TryParseNumber(string? text, int whenMissing, int maximum, out int number)
    {
        number = whenMissing;
        return text is null || (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number) && number >= 1 && number <= maximum);
    }
}
