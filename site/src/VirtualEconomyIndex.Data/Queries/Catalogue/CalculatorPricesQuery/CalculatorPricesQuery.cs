using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Fees;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Queries;

/// <summary>
/// At most 3 statements when nothing is cached: the game with its displayed marketplaces (cached on its own), the variants
/// with their reference prices, and the listing summaries. Fees come from configuration, not from the database.
/// </summary>
internal sealed class CalculatorPricesQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery,
    TimeProvider timeProvider,
    IOptions<FreshnessOptions> freshnessOptions,
    IMarketplaceFeeScheduleProvider feeScheduleProvider) : ICalculatorPricesQuery
{
    private const string CacheKeyPrefix = "CalculatorPrices";

    public async Task<CalculatorPricesReadModel?> GetAsync(CalculatorPricesRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.GameSlug);
        ArgumentNullException.ThrowIfNull(request.VariantIdentifiers);
        ArgumentNullException.ThrowIfNull(request.MarketHashNames);

        var entryCount = request.VariantIdentifiers.Count + request.MarketHashNames.Count;
        if (entryCount > CalculatorPricesRequest.MaximumEntries)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request),
                entryCount,
                $"A request holds at most {CalculatorPricesRequest.MaximumEntries} variant identifiers and market hash names together.");
        }

        foreach (var name in request.MarketHashNames)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
        }

        var gameContext = await cachedQuery.GetOrCreateAsync(
            $"{CacheKeyPrefix}:game:{request.GameSlug}",
            QueryCachePolicyNames.Tool,
            [CacheTags.PricesAll],
            token => LoadGameContextAsync(request.GameSlug, token),
            cancellationToken);
        if (gameContext is null)
        {
            return null;
        }

        var identifiers = request.VariantIdentifiers.Distinct().Order().ToList();
        var names = request.MarketHashNames.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();

        return await cachedQuery.GetOrCreateAsync(
            $"{CacheKeyPrefix}:{request.GameSlug}:{HashEntries(identifiers, names)}",
            QueryCachePolicyNames.Tool,
            [CacheTags.Prices(gameContext.GameIdentifier)],
            token => LoadAsync(gameContext, identifiers, names, request.MarketHashNames, token),
            cancellationToken);
    }

    private static string HashEntries(List<int> identifiers, List<string> names)
    {
        var text = new StringBuilder();
        foreach (var identifier in identifiers)
        {
            text.Append(identifier.ToString(CultureInfo.InvariantCulture)).Append(',');
        }

        text.Append('|');
        foreach (var name in names)
        {
            text.Append(name.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(name).Append('\n');
        }

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())));
    }

    private async Task<CalculatorPricesGameContext?> LoadGameContextAsync(string gameSlug, CancellationToken cancellationToken)
    {
        var rows = await (
            from game in context.Set<Game>().AsNoTracking()
            where game.Slug == gameSlug
            from marketplace in context.Set<Marketplace>().AsNoTracking().Where(candidate => candidate.IsDisplayed).DefaultIfEmpty()
            select new
            {
                game.Identifier,
                MarketplaceIdentifier = (short?)marketplace!.Identifier,
                ConnectorName = marketplace.ConnectorName,
                Slug = marketplace.Slug,
                Name = marketplace.Name,
            }).ToListAsync(cancellationToken);

        if (rows.Count == 0)
        {
            return null;
        }

        var marketplaces = rows
            .Where(row => row.MarketplaceIdentifier is not null)
            .Select(row => new CalculatorPricesDisplayedMarketplace(row.MarketplaceIdentifier!.Value, row.ConnectorName, row.Slug, row.Name))
            .OrderBy(marketplace => marketplace.Name, StringComparer.Ordinal)
            .ToList();
        return new CalculatorPricesGameContext(rows[0].Identifier, marketplaces);
    }

    private async Task<CalculatorPricesReadModel?> LoadAsync(
        CalculatorPricesGameContext gameContext,
        List<int> identifiers,
        List<string> names,
        IReadOnlyList<string> requestedNames,
        CancellationToken cancellationToken)
    {
        var fees = gameContext.Marketplaces
            .Select(marketplace => feeScheduleProvider.Get(marketplace.ConnectorName))
            .ToList();

        if (identifiers.Count == 0 && names.Count == 0)
        {
            return new CalculatorPricesReadModel([], fees, []);
        }

        var gameIdentifier = gameContext.GameIdentifier;
        var nullableNames = names.Select(name => (string?)name).ToList();

        var variants = await (
            from variant in context.Set<ItemVariant>().AsNoTracking()
            where variant.GameIdentifier == gameIdentifier
                && (identifiers.Contains(variant.Identifier) || nullableNames.Contains(variant.MarketHashName))
            join item in context.Set<Item>().AsNoTracking() on variant.ItemIdentifier equals item.Identifier
            join referencePrice in context.Set<ReferencePrice>().AsNoTracking() on variant.Identifier equals referencePrice.VariantIdentifier into referencePrices
            from referencePrice in referencePrices.DefaultIfEmpty()
            orderby variant.Identifier
            select new
            {
                variant.Identifier,
                variant.MarketHashName,
                ItemName = item.Name,
                ItemSlug = item.Slug,
                VariantLabel = variant.Label,
                VariantSlug = variant.Slug,
                variant.AttributesJson,
                ReferenceAmount = (decimal?)referencePrice!.Price,
                ReferenceCalculatedAtUtc = (DateTime?)referencePrice.CalculatedAtUtc,
            }).ToListAsync(cancellationToken);

        var unmatchedNames = requestedNames
            .Distinct(StringComparer.Ordinal)
            .Where(requested => !variants.Any(variant => string.Equals(variant.MarketHashName, requested, StringComparison.Ordinal)))
            .ToList();

        var listingsByVariant = await LoadListingsAsync(gameContext, variants.Select(variant => variant.Identifier).ToList(), cancellationToken);
        var currencyCode = CurrencyCode.UnitedStatesDollar.Value;

        var variantModels = variants
            .Select(variant => new CalculatorPricesVariantReadModel(
                variant.Identifier,
                variant.MarketHashName,
                variant.ItemName,
                variant.ItemSlug,
                variant.VariantLabel,
                variant.VariantSlug,
                variant.AttributesJson,
                variant.ReferenceAmount is { } amount && variant.ReferenceCalculatedAtUtc is { } calculatedAtUtc
                    ? new PriceReadModel(amount, currencyCode, null, null, calculatedAtUtc)
                    : null,
                listingsByVariant.TryGetValue(variant.Identifier, out var listings) ? listings : []))
            .ToList();

        return new CalculatorPricesReadModel(variantModels, fees, unmatchedNames);
    }

    private async Task<Dictionary<int, IReadOnlyList<CalculatorPricesMarketplaceReadModel>>> LoadListingsAsync(
        CalculatorPricesGameContext gameContext,
        List<int> variantIdentifiers,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<int, IReadOnlyList<CalculatorPricesMarketplaceReadModel>>();
        if (variantIdentifiers.Count == 0 || gameContext.Marketplaces.Count == 0)
        {
            return result;
        }

        var marketplaceIdentifiers = gameContext.Marketplaces.Select(marketplace => marketplace.Identifier).ToList();
        var oldestAllowedUtc = timeProvider.GetUtcNow().UtcDateTime - TimeSpan.FromMinutes(freshnessOptions.Value.ExpiredAfterMinutes);

        var summaries = await context.Set<MarketplaceListingSummary>()
            .AsNoTracking()
            .Where(summary => variantIdentifiers.Contains(summary.VariantIdentifier)
                && marketplaceIdentifiers.Contains(summary.MarketplaceIdentifier)
                && summary.LowestPrice != null
                && summary.LastSeenAtUtc >= oldestAllowedUtc)
            .Select(summary => new
            {
                summary.VariantIdentifier,
                summary.MarketplaceIdentifier,
                summary.LowestPrice,
                summary.Quantity,
                summary.LastSeenAtUtc,
            })
            .ToListAsync(cancellationToken);

        var marketplacesByIdentifier = gameContext.Marketplaces.ToDictionary(marketplace => marketplace.Identifier);
        var currencyCode = CurrencyCode.UnitedStatesDollar.Value;

        foreach (var group in summaries.GroupBy(summary => summary.VariantIdentifier))
        {
            result[group.Key] = group
                .Select(summary =>
                {
                    var marketplace = marketplacesByIdentifier[summary.MarketplaceIdentifier];
                    return new CalculatorPricesMarketplaceReadModel(
                        marketplace.Name,
                        marketplace.Slug,
                        marketplace.ConnectorName,
                        new PriceReadModel(summary.LowestPrice!.Value, currencyCode, marketplace.Name, marketplace.Slug, DateTime.SpecifyKind(summary.LastSeenAtUtc, DateTimeKind.Utc)),
                        summary.Quantity);
                })
                .OrderBy(model => model.MarketplaceName, StringComparer.Ordinal)
                .ToList();
        }

        return result;
    }
}
