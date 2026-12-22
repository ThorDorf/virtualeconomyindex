using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MySqlConnector;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>
/// Inserts the prices and history of the sample catalogue (<see cref="SampleCatalogue"/>): listing summaries, reference
/// prices, hourly and daily rollups, raw observations, exchange rates, index constituents and values, movers,
/// capitalisation snapshots and container valuations. All numbers come from <see cref="SampleDataContext.Random"/>,
/// drawn in a fixed order: per variant by identifier (the marketplaces by identifier, then the price walk from the
/// newest day back), then the exchange rates, then the containers. Pinned values (<see cref="PricesSamplePins"/>) override generation.
/// </summary>
internal sealed class PricesSampleDataPart : ISampleDataPart
{
    public const int PartOrder = 200;

    private const string CounterStrike2WeaponSkinClassKey = "WeaponSkin";
    private const string ContainerClassKey = "Container";

    private readonly IServiceProvider serviceProvider;

    public PricesSampleDataPart(IServiceProvider serviceProvider)
    {
        this.serviceProvider = serviceProvider;
    }

    public int Order => PartOrder;

    public async Task SeedAsync(SampleDataContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var database = context.Context;
        var timeline = new SampleTimeline(context.NowUtc);
        var catalogue = await LoadCatalogueAsync(database, cancellationToken);

        var markets = DrawMarkets(catalogue, timeline, context.Random);
        var summaries = CreateSummaries(markets, timeline);

        var referenceHourly = new Dictionary<int, ReferencePriceHourly[]>();
        var referenceDaily = new Dictionary<int, ReferencePriceDaily[]>();
        foreach (var market in markets)
        {
            referenceHourly[market.VariantIdentifier] = CreateReferenceHourly(market, timeline);
            referenceDaily[market.VariantIdentifier] = CreateReferenceDaily(market, timeline);
        }

        ApplyPinnedHistory(catalogue, markets, referenceHourly, referenceDaily);
        var references = CreateReferencePrices(markets, referenceHourly, referenceDaily, timeline);

        var exchangeRates = await CreateExchangeRatesAsync(database, timeline, context.Random, cancellationToken);
        var indexOutputs = CreateIndexes(catalogue, markets, timeline, await database.Set<MarketIndex>().AsNoTracking()
                .Select(index => new CatalogueIndex(index.Identifier, index.Slug, index.BaseValue))
                .ToListAsync(cancellationToken));
        var movers = CreateMovers(catalogue, references, timeline);
        var capitalisation = CreateCapitalisation(catalogue, markets, timeline);
        var valuations = await CreateContainerValuationsAsync(database, catalogue, markets, referenceDaily, timeline, context.Random, cancellationToken);

        await using (var connection = await context.DataSource.OpenConnectionAsync(cancellationToken))
        {
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
            await SampleBulkInserter.InsertAsync(database, connection, transaction, summaries, cancellationToken);
            await SampleBulkInserter.InsertAsync(database, connection, transaction, references.Select(reference => reference.Row).ToList(), cancellationToken);
            await SampleBulkInserter.InsertAsync(database, connection, transaction, CreatePriceRollupsHourly(markets, timeline), cancellationToken);
            await SampleBulkInserter.InsertAsync(database, connection, transaction, CreatePriceRollupsDaily(markets, timeline), cancellationToken);
            await SampleBulkInserter.InsertAsync(database, connection, transaction, referenceHourly.SelectMany(pair => pair.Value).ToList(), cancellationToken);
            await SampleBulkInserter.InsertAsync(database, connection, transaction, referenceDaily.SelectMany(pair => pair.Value).ToList(), cancellationToken);
            await SampleBulkInserter.InsertAsync(database, connection, transaction, exchangeRates, cancellationToken);
            await SampleBulkInserter.InsertAsync(database, connection, transaction, indexOutputs.SelectMany(pair => pair.Value.Constituents).ToList(), cancellationToken);
            await SampleBulkInserter.InsertAsync(database, connection, transaction, indexOutputs.SelectMany(pair => pair.Value.Values).ToList(), cancellationToken);
            await SampleBulkInserter.InsertAsync(database, connection, transaction, movers, cancellationToken);
            await SampleBulkInserter.InsertAsync(database, connection, transaction, capitalisation, cancellationToken);
            await SampleBulkInserter.InsertAsync(database, connection, transaction, valuations, cancellationToken);
            await UpdateIndexesAsync(connection, transaction, indexOutputs, timeline, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        await ResolveObservationWriter(context).WriteAsync(CreateObservations(markets, timeline), cancellationToken);
    }

    private IPriceObservationWriter ResolveObservationWriter(SampleDataContext context) =>
        serviceProvider.GetService<IPriceObservationWriter>()
        ?? new PriceObservationWriter(
            context.DataSource,
            TimeProvider.System,
            NullLogger<PriceObservationWriter>.Instance,
            Options.Create(new PriceObservationWriterOptions()));

    private static async Task<CatalogueSnapshot> LoadCatalogueAsync(VirtualEconomyIndexDbContext database, CancellationToken cancellationToken)
    {
        var game = await database.Set<Game>().AsNoTracking().SingleAsync(candidate => candidate.Slug == SampleCatalogue.GameSlug, cancellationToken);
        var classKeys = await database.Set<ItemClass>().AsNoTracking()
            .ToDictionaryAsync(itemClass => itemClass.Identifier, itemClass => itemClass.ClassKey, cancellationToken);
        var items = await database.Set<Item>().AsNoTracking().OrderBy(item => item.Identifier)
            .Select(item => new CatalogueItem(item.Identifier, item.SourceKey, item.Slug, item.ItemClassIdentifier, item.DefaultVariantIdentifier))
            .ToListAsync(cancellationToken);
        var variants = await database.Set<ItemVariant>().AsNoTracking().OrderBy(variant => variant.Identifier)
            .Select(variant => new CatalogueVariant(variant.Identifier, variant.ItemIdentifier, variant.MarketHashName, variant.Slug))
            .ToListAsync(cancellationToken);
        return new CatalogueSnapshot(
            game.Identifier,
            items.Select(item => item with { ClassKey = classKeys[item.ItemClassIdentifier] }).ToList(),
            variants);
    }

    /// <summary>Draws the current asks and the price walk of every variant, in variant order.</summary>
    private static List<SampleVariantMarket> DrawMarkets(CatalogueSnapshot catalogue, SampleTimeline timeline, Random random)
    {
        var sampleItems = SampleCatalogue.Items.ToDictionary(item => item.SourceKey, StringComparer.Ordinal);
        var itemsByIdentifier = catalogue.Items.ToDictionary(item => item.Identifier);
        var basePrices = new Dictionary<string, Dictionary<string, decimal>>(StringComparer.Ordinal);
        var markets = new List<SampleVariantMarket>();

        foreach (var variant in catalogue.Variants)
        {
            var item = itemsByIdentifier[variant.ItemIdentifier];
            var sampleItem = sampleItems[item.SourceKey];
            if (!basePrices.TryGetValue(item.SourceKey, out var pricesByName))
            {
                pricesByName = SampleCatalogue.GetVariants(sampleItem)
                    .ToDictionary(sampleVariant => sampleVariant.MarketHashName, sampleVariant => sampleVariant.BasePrice, StringComparer.Ordinal);
                basePrices[item.SourceKey] = pricesByName;
            }

            var basePrice = pricesByName[variant.MarketHashName ?? sampleItem.Name];
            var isDefault = item.DefaultVariantIdentifier == variant.Identifier;
            var isPinned = PricesSamplePins.IsPinned(item.Slug, variant.Slug);

            var draws = SampleCatalogue.Marketplaces
                .Select(marketplace => new MarketplaceDraw(
                    marketplace.Identifier,
                    random.NextDouble(),
                    random.NextDouble(),
                    random.Next(),
                    random.Next(),
                    random.NextDouble(),
                    random.Next()))
                .ToList();

            var listed = draws
                .Where(draw => sampleItem.Coverage switch
                {
                    SampleMarketplaceCoverage.AllMarketplaces => draw.Presence < PricesSampleSettings.ListingCoverage || isDefault || isPinned,
                    SampleMarketplaceCoverage.SkinportOnly => draw.MarketplaceIdentifier == 1,
                    _ => false,
                })
                .ToList();
            if (listed.Count == 0)
            {
                continue;
            }

            var prices = listed.ToDictionary(
                draw => draw.MarketplaceIdentifier,
                draw => PricesSamplePins.Find(item.Slug, variant.Slug, draw.MarketplaceIdentifier)?.Price
                    ?? Math.Max(0.01m, Math.Round(
                        basePrice * PricesSampleSettings.MarketplaceFactors[draw.MarketplaceIdentifier] * (1m + (((decimal)draw.Noise * 2m) - 1m) * 0.03m),
                        2,
                        MidpointRounding.AwayFromZero)));
            var lowestAsk = prices.Values.Min();

            var asks = listed.Select(draw =>
            {
                var pin = PricesSamplePins.Find(item.Slug, variant.Slug, draw.MarketplaceIdentifier);
                var price = prices[draw.MarketplaceIdentifier];
                var isCommunityMarket = draw.MarketplaceIdentifier == 4;
                return new SampleMarketplaceAsk(
                    draw.MarketplaceIdentifier,
                    price,
                    pin?.Quantity ?? (isCommunityMarket ? 20 + (draw.Quantity % 380) : 1 + (draw.Quantity % 60)),
                    Math.Round(price * 1.04m, 2, MidpointRounding.AwayFromZero),
                    isCommunityMarket
                        ? pin?.HighestBuyOrderPrice ?? Math.Round(lowestAsk * (0.90m + (0.05m * (decimal)draw.BuyOrder)), 2, MidpointRounding.AwayFromZero)
                        : null,
                    isCommunityMarket ? pin?.SalesCountLast24Hours ?? (draw.Sales % 80) : null,
                    timeline.Now.AddMinutes(-(PricesSampleSettings.SummaryAgeMinutes
                        + (draw.MinutesSinceChange % (PricesSampleSettings.MaximumMinutesSinceChange - PricesSampleSettings.SummaryAgeMinutes)))));
            }).ToList();

            markets.Add(new SampleVariantMarket(variant.Identifier, variant.ItemIdentifier, asks, SamplePriceWalk.Generate(timeline, random)));
        }

        return markets;
    }

    private static List<MarketplaceListingSummary> CreateSummaries(List<SampleVariantMarket> markets, SampleTimeline timeline) =>
        markets
            .SelectMany(market => market.Asks.Select(ask => new MarketplaceListingSummary
            {
                VariantIdentifier = market.VariantIdentifier,
                MarketplaceIdentifier = ask.MarketplaceIdentifier,
                LowestPrice = ask.Price,
                Quantity = ask.Quantity,
                MedianPrice = ask.MedianPrice,
                HighestBuyOrderPrice = ask.HighestBuyOrderPrice,
                SalesCountLast24Hours = ask.SalesCountLast24Hours,
                ListingUrl = null,
                LastChangedAtUtc = ask.LastChangedAtUtc,
                LastSeenAtUtc = timeline.SummaryConfirmedAtUtc,
            }))
            .ToList();

    /// <summary>The 168 hours ending with the anchor hour, oldest first.</summary>
    private static ReferencePriceHourly[] CreateReferenceHourly(SampleVariantMarket market, SampleTimeline timeline)
    {
        var rows = new ReferencePriceHourly[PricesSampleSettings.HourlyHistoryHours];
        for (var position = 0; position < rows.Length; position++)
        {
            var bucket = timeline.NowHour.AddHours(-(rows.Length - 1 - position));
            rows[position] = new ReferencePriceHourly
            {
                VariantIdentifier = market.VariantIdentifier,
                BucketStartUtc = bucket,
                Price = market.ReferencePriceAt(bucket),
                MarketplaceCount = (byte)market.Asks.Count,
                TotalQuantity = market.TotalQuantity,
            };
        }

        return rows;
    }

    /// <summary>The 120 days ending today, oldest first; a day opens at its midnight and closes at the next (today closes at the anchor hour).</summary>
    private static ReferencePriceDaily[] CreateReferenceDaily(SampleVariantMarket market, SampleTimeline timeline)
    {
        var rows = new ReferencePriceDaily[PricesSampleSettings.HistoryDays];
        for (var position = 0; position < rows.Length; position++)
        {
            var date = timeline.DaysAgo(rows.Length - 1 - position);
            var closeTime = date == timeline.Today ? timeline.NowHour : SampleTimeline.Midnight(date.AddDays(1));
            var open = market.ReferencePriceAt(SampleTimeline.Midnight(date));
            var close = market.ReferencePriceAt(closeTime);
            rows[position] = new ReferencePriceDaily
            {
                VariantIdentifier = market.VariantIdentifier,
                PriceDate = date,
                OpenPrice = open,
                HighPrice = Math.Max(open, close),
                LowPrice = Math.Min(open, close),
                ClosePrice = close,
                MarketplaceCount = (byte)market.Asks.Count,
                TotalQuantity = market.TotalQuantity,
                ListedValue = market.ListedValueAt(closeTime),
            };
        }

        return rows;
    }

    /// <summary>The history points behind the three changes of the pinned variant (task DAT-033 step 5).</summary>
    private static void ApplyPinnedHistory(
        CatalogueSnapshot catalogue,
        List<SampleVariantMarket> markets,
        Dictionary<int, ReferencePriceHourly[]> referenceHourly,
        Dictionary<int, ReferencePriceDaily[]> referenceDaily)
    {
        var pinned = FindVariant(catalogue, PricesSamplePins.PinnedItemSlug, PricesSamplePins.PinnedVariantSlug);
        if (!markets.Any(market => market.VariantIdentifier == pinned))
        {
            return;
        }

        referenceHourly[pinned][ChangeHourlyIndex].Price = PricesSamplePins.PinnedHourlyPrice24HoursAgo;
        SetClose(referenceDaily[pinned][ChangeDailyIndex7Days], PricesSamplePins.PinnedDailyClose7DaysAgo);
        SetClose(referenceDaily[pinned][ChangeDailyIndex30Days], PricesSamplePins.PinnedDailyClose30DaysAgo);
    }

    private static int ChangeHourlyIndex => PricesSampleSettings.HourlyHistoryHours - 1 - 24;

    private static int ChangeDailyIndex7Days => PricesSampleSettings.HistoryDays - 1 - 7;

    private static int ChangeDailyIndex30Days => PricesSampleSettings.HistoryDays - 1 - 30;

    private static void SetClose(ReferencePriceDaily row, decimal close)
    {
        row.ClosePrice = close;
        row.HighPrice = Math.Max(row.OpenPrice!.Value, close);
        row.LowPrice = Math.Min(row.OpenPrice!.Value, close);
    }

    private static int FindVariant(CatalogueSnapshot catalogue, string itemSlug, string variantSlug)
    {
        var item = catalogue.Items.Single(candidate => candidate.Slug == itemSlug);
        return catalogue.Variants.Single(variant => variant.ItemIdentifier == item.Identifier && variant.Slug == variantSlug).Identifier;
    }

    private static List<ReferenceEntry> CreateReferencePrices(
        List<SampleVariantMarket> markets,
        Dictionary<int, ReferencePriceHourly[]> referenceHourly,
        Dictionary<int, ReferencePriceDaily[]> referenceDaily,
        SampleTimeline timeline)
    {
        var entries = new List<ReferenceEntry>(markets.Count);
        foreach (var market in markets)
        {
            var result = ReferencePriceCalculator.Calculate(
                market.Asks
                    .Select(ask => new MarketplaceAsk(ask.MarketplaceIdentifier, ask.Price, ask.Quantity, timeline.SummaryConfirmedAtUtc, true))
                    .ToList(),
                PricesSampleSettings.ReferencePriceRule,
                timeline.Now,
                null);
            if (result.Price is null)
            {
                continue;
            }

            var earlier24Hours = referenceHourly[market.VariantIdentifier][ChangeHourlyIndex].Price;
            var earlier7Days = referenceDaily[market.VariantIdentifier][ChangeDailyIndex7Days].ClosePrice;
            var earlier30Days = referenceDaily[market.VariantIdentifier][ChangeDailyIndex30Days].ClosePrice;
            var changes = PriceChangeCalculator.Calculate(result.Price, earlier24Hours, earlier7Days, earlier30Days);
            var spread = SpreadCalculator.Calculate(result.LowestPrice, SpreadCalculator.HighestBid(market.Asks.Select(ask => ask.HighestBuyOrderPrice)));
            var volume = market.Asks.Where(ask => ask.SalesCountLast24Hours is not null).Select(ask => (decimal?)ask.SalesCountLast24Hours).Sum();
            var liquidity = LiquidityScoreCalculator.Calculate(
                market.Asks.Any(ask => ask.SalesCountLast24Hours is not null) ? volume : null,
                result.TotalQuantity,
                result.MarketplaceCount,
                spread?.Percent,
                LiquidityScoreRule.Default);

            entries.Add(new ReferenceEntry(
                new ReferencePrice
                {
                    VariantIdentifier = market.VariantIdentifier,
                    Price = result.Price,
                    LowestPrice = result.LowestPrice,
                    HighestPrice = result.HighestPrice,
                    LowestMarketplaceIdentifier = result.LowestMarketplaceIdentifier,
                    MarketplaceCount = (byte)result.MarketplaceCount,
                    SpreadPercent = spread?.Percent,
                    TotalQuantity = result.TotalQuantity,
                    ListedValue = result.ListedValue,
                    ChangePercent24Hours = changes.Change24Hours?.Percent,
                    ChangePercent7Days = changes.Change7Days?.Percent,
                    ChangePercent30Days = changes.Change30Days?.Percent,
                    LiquidityScore = (byte)liquidity,
                    PriceChangedAtUtc = market.Asks.Max(ask => ask.LastChangedAtUtc),
                    CalculatedAtUtc = timeline.SummaryConfirmedAtUtc,
                },
                earlier24Hours,
                earlier7Days,
                earlier30Days));
        }

        return entries;
    }

    private static List<PriceRollupHourly> CreatePriceRollupsHourly(List<SampleVariantMarket> markets, SampleTimeline timeline)
    {
        var rows = new List<PriceRollupHourly>();
        foreach (var market in markets)
        {
            foreach (var ask in market.Asks)
            {
                for (var hoursAgo = PricesSampleSettings.HourlyHistoryHours; hoursAgo >= 1; hoursAgo--)
                {
                    var bucket = timeline.NowHour.AddHours(-hoursAgo);
                    var open = market.PriceAt(ask, bucket);
                    var close = market.PriceAt(ask, bucket.AddHours(1));
                    rows.Add(new PriceRollupHourly
                    {
                        VariantIdentifier = market.VariantIdentifier,
                        MarketplaceIdentifier = ask.MarketplaceIdentifier,
                        BucketStartUtc = bucket,
                        OpenPrice = open,
                        HighPrice = Math.Max(open, close),
                        LowPrice = Math.Min(open, close),
                        ClosePrice = close,
                        CloseQuantity = ask.Quantity,
                        ObservationCount = PricesSampleSettings.ObservationsPerHour,
                    });
                }
            }
        }

        return rows;
    }

    private static List<PriceRollupDaily> CreatePriceRollupsDaily(List<SampleVariantMarket> markets, SampleTimeline timeline)
    {
        var rows = new List<PriceRollupDaily>();
        foreach (var market in markets)
        {
            foreach (var ask in market.Asks)
            {
                for (var daysAgo = PricesSampleSettings.HistoryDays - 1; daysAgo >= 0; daysAgo--)
                {
                    var date = timeline.DaysAgo(daysAgo);
                    var start = SampleTimeline.Midnight(date);
                    var end = daysAgo == 0 ? timeline.NowHour : start.AddDays(1);
                    var open = market.PriceAt(ask, start);
                    var close = market.PriceAt(ask, end);
                    rows.Add(new PriceRollupDaily
                    {
                        VariantIdentifier = market.VariantIdentifier,
                        MarketplaceIdentifier = ask.MarketplaceIdentifier,
                        BucketDate = date,
                        OpenPrice = open,
                        HighPrice = Math.Max(open, close),
                        LowPrice = Math.Min(open, close),
                        ClosePrice = close,
                        CloseQuantity = ask.Quantity,
                        ObservationCount = (short)Math.Max(1, (end - start).TotalHours * PricesSampleSettings.ObservationsPerHour),
                    });
                }
            }
        }

        return rows;
    }

    /// <summary>Two observations per series and hour for the last 2 days: at the full hour (the price at that moment) and at minute 55 (the price an hour later, which is the close of the hourly rollup).</summary>
    private static List<PriceObservationRow> CreateObservations(List<SampleVariantMarket> markets, SampleTimeline timeline)
    {
        var rows = new List<PriceObservationRow>();
        foreach (var market in markets)
        {
            foreach (var ask in market.Asks)
            {
                for (var hoursAgo = PricesSampleSettings.ObservationHours; hoursAgo >= 1; hoursAgo--)
                {
                    var bucket = timeline.NowHour.AddHours(-hoursAgo);
                    rows.Add(new PriceObservationRow(market.VariantIdentifier, ask.MarketplaceIdentifier, bucket, market.PriceAt(ask, bucket), ask.Quantity));
                    rows.Add(new PriceObservationRow(
                        market.VariantIdentifier,
                        ask.MarketplaceIdentifier,
                        bucket.AddMinutes(PricesSampleSettings.SecondObservationMinute),
                        market.PriceAt(ask, bucket.AddHours(1)),
                        ask.Quantity));
                }
            }
        }

        return rows;
    }

    private static async Task<List<ExchangeRate>> CreateExchangeRatesAsync(
        VirtualEconomyIndexDbContext database,
        SampleTimeline timeline,
        Random random,
        CancellationToken cancellationToken)
    {
        var currencies = await database.Set<Currency>().AsNoTracking()
            .Where(currency => PricesSampleSettings.ExchangeRates.Keys.Contains(currency.Code))
            .OrderBy(currency => currency.Identifier)
            .ToListAsync(cancellationToken);

        var rows = new List<ExchangeRate>();
        foreach (var currency in currencies)
        {
            var rate = PricesSampleSettings.ExchangeRates[currency.Code];
            for (var daysAgo = 0; daysAgo < PricesSampleSettings.HistoryDays; daysAgo++)
            {
                var date = timeline.DaysAgo(daysAgo);
                rows.Add(new ExchangeRate
                {
                    CurrencyIdentifier = currency.Identifier,
                    RateDate = date,
                    UnitsPerUnitedStatesDollar = rate,
                    SourceName = PricesSampleSettings.ExchangeRateSourceName,
                    ImportedAtUtc = new[] { SampleTimeline.Midnight(date).AddHours(16), timeline.Now }.Min(),
                });

                var draw = (decimal)((random.NextDouble() * 2d) - 1d);
                if (currency.Code != SampleCatalogue.UnitedStatesDollarCode)
                {
                    rate = Math.Round(rate / (1m + (draw * PricesSampleSettings.MaximumExchangeRateStep)), 8, MidpointRounding.AwayFromZero);
                }
            }
        }

        return rows;
    }

    private static Dictionary<short, SampleIndexOutput> CreateIndexes(
        CatalogueSnapshot catalogue,
        List<SampleVariantMarket> markets,
        SampleTimeline timeline,
        List<CatalogueIndex> indexes)
    {
        var marketsByVariant = markets.ToDictionary(market => market.VariantIdentifier);
        var defaultMarket = (CatalogueItem item) => marketsByVariant[item.DefaultVariantIdentifier!.Value];
        var outputs = new Dictionary<short, SampleIndexOutput>();

        // The catalogue part sets the base date of every index to this many days before the anchor day (the Oracle provider cannot read DATE columns into DateOnly).
        var baseDate = timeline.DaysAgo(SampleCatalogue.IndexBaseDateDaysBeforeNow);

        var hundred = indexes.Single(index => index.Slug == PricesSampleSettings.CounterStrike2HundredSlug);
        var skins = catalogue.Items
            .Where(item => item.ClassKey == CounterStrike2WeaponSkinClassKey)
            .Take(PricesSampleSettings.CounterStrike2HundredConstituentCount)
            .Select(defaultMarket)
            .ToList();
        outputs[hundred.Identifier] = SampleIndexSeries.Build(
            new SampleIndexPlan(
                hundred.Identifier, baseDate, hundred.BaseValue, skins,
                PricesSamplePins.PinnedIndexCurrentValue, PricesSamplePins.PinnedIndexPreviousClose),
            timeline);

        var caseIndex = indexes.Single(index => index.Slug == PricesSampleSettings.CounterStrike2CaseIndexSlug);
        var cases = catalogue.Items.Where(item => item.ClassKey == ContainerClassKey).Select(defaultMarket).ToList();
        outputs[caseIndex.Identifier] = SampleIndexSeries.Build(
            new SampleIndexPlan(caseIndex.Identifier, baseDate, caseIndex.BaseValue, cases, null, null),
            timeline);

        return outputs;
    }

    private static List<MoversSnapshot> CreateMovers(CatalogueSnapshot catalogue, List<ReferenceEntry> references, SampleTimeline timeline)
    {
        var windows = new (string Key, Func<ReferenceEntry, decimal?> Change, Func<ReferenceEntry, decimal?> Earlier)[]
        {
            (MoversWindowKeys.Hours24, entry => entry.Row.ChangePercent24Hours, entry => entry.Earlier24Hours),
            (MoversWindowKeys.Days7, entry => entry.Row.ChangePercent7Days, entry => entry.Earlier7Days),
            (MoversWindowKeys.Days30, entry => entry.Row.ChangePercent30Days, entry => entry.Earlier30Days),
        };

        var rows = new List<MoversSnapshot>();
        foreach (var (key, change, earlier) in windows)
        {
            var candidates = references
                .Where(entry => change(entry) is not null && earlier(entry) is not null)
                .Where(entry => entry.Row.Price >= PricesSampleSettings.MoversMinimumPrice)
                .Where(entry => entry.Row.MarketplaceCount >= PricesSampleSettings.MoversMinimumMarketplaces)
                .Where(entry => entry.Row.LiquidityScore >= PricesSampleSettings.MoversMinimumLiquidityScore)
                .ToList();
            foreach (var (direction, ordered) in new[]
            {
                (MoversDirection.Gainers, candidates.OrderByDescending(entry => change(entry)).ThenBy(entry => entry.Row.VariantIdentifier)),
                (MoversDirection.Losers, candidates.OrderBy(entry => change(entry)).ThenBy(entry => entry.Row.VariantIdentifier)),
            })
            {
                short position = 0;
                foreach (var entry in ordered.Take(PricesSampleSettings.MoversListSize))
                {
                    position++;
                    rows.Add(new MoversSnapshot
                    {
                        CreatedAtUtc = timeline.Now,
                        GameIdentifier = catalogue.GameIdentifier,
                        WindowKey = key,
                        Direction = direction,
                        Position = position,
                        VariantIdentifier = entry.Row.VariantIdentifier,
                        Price = entry.Row.Price!.Value,
                        PreviousPrice = earlier(entry)!.Value,
                        ChangePercent = change(entry)!.Value,
                        CalculatedAtUtc = timeline.SummaryConfirmedAtUtc,
                    });
                }
            }
        }

        return rows;
    }

    /// <summary>120 daily closes (at 00:00 of the last 120 days, today included) and 48 hourly rows; a row at a midnight is the daily close.</summary>
    private static List<MarketCapitalisationSnapshot> CreateCapitalisation(
        CatalogueSnapshot catalogue,
        List<SampleVariantMarket> markets,
        SampleTimeline timeline)
    {
        var snapshots = new SortedDictionary<DateTime, MarketCapitalisationSnapshot>();

        MarketCapitalisationSnapshot Create(DateTime time, bool isDailyClose) => new()
        {
            ScopeType = CapitalisationScopeType.Game,
            ScopeIdentifier = catalogue.GameIdentifier,
            SnapshotAtUtc = time,
            IsDailyClose = isDailyClose,
            ListedValue = markets.Sum(market => market.ListedValueAt(time)),
            EstimatedCapitalisation = null,
            VariantCount = catalogue.Variants.Count,
            PricedVariantCount = markets.Count,
        };

        for (var daysAgo = PricesSampleSettings.HistoryDays - 1; daysAgo >= 0; daysAgo--)
        {
            var midnight = SampleTimeline.Midnight(timeline.DaysAgo(daysAgo));
            snapshots[midnight] = Create(midnight, true);
        }

        for (var hoursAgo = PricesSampleSettings.HourlySnapshotCount - 1; hoursAgo >= 0; hoursAgo--)
        {
            var time = timeline.NowHour.AddHours(-hoursAgo);
            if (!snapshots.ContainsKey(time))
            {
                snapshots[time] = Create(time, time.TimeOfDay == TimeSpan.Zero);
            }
        }

        return snapshots.Values.ToList();
    }

    private static async Task<List<ContainerValuationDaily>> CreateContainerValuationsAsync(
        VirtualEconomyIndexDbContext database,
        CatalogueSnapshot catalogue,
        List<SampleVariantMarket> markets,
        Dictionary<int, ReferencePriceDaily[]> referenceDaily,
        SampleTimeline timeline,
        Random random,
        CancellationToken cancellationToken)
    {
        var containers = await database.Set<Container>().AsNoTracking().OrderBy(container => container.Identifier).ToListAsync(cancellationToken);
        var contents = await database.Set<ContainerContent>().AsNoTracking().ToListAsync(cancellationToken);
        var itemsByIdentifier = catalogue.Items.ToDictionary(item => item.Identifier);
        var pricedVariants = markets.Select(market => market.VariantIdentifier).ToHashSet();

        // A key that no marketplace lists (the Operation Phoenix key of the sample) has no price: the opening cost is then the container alone.
        IReadOnlyList<decimal>? Closes(int itemIdentifier) =>
            referenceDaily.TryGetValue(itemsByIdentifier[itemIdentifier].DefaultVariantIdentifier!.Value, out var rows)
                ? rows.Select(row => row.ClosePrice!.Value).ToList()
                : null;

        var rows = new List<ContainerValuationDaily>();
        foreach (var container in containers)
        {
            var containerContents = contents.Where(content => content.ContainerIdentifier == container.Identifier).ToList();
            var pricedShare = Math.Round(
                (decimal)containerContents.Count(content => pricedVariants.Contains(itemsByIdentifier[content.ItemIdentifier].DefaultVariantIdentifier ?? 0))
                    / Math.Max(1, containerContents.Count),
                4,
                MidpointRounding.AwayFromZero);
            var isPinned = itemsByIdentifier[container.ItemIdentifier].Slug == PricesSamplePins.CaseItemSlug;
            rows.AddRange(SampleContainerValuations.Build(
                new SampleContainerPlan(
                    container.Identifier,
                    Closes(container.ItemIdentifier)!,
                    container.KeyItemIdentifier is { } keyItem ? Closes(keyItem) : null,
                    pricedShare,
                    isPinned ? PricesSamplePins.PinnedCaseExpectedValue : null),
                timeline,
                random));
        }

        return rows;
    }

    private static async Task UpdateIndexesAsync(
        MySqlConnection connection,
        MySqlTransaction transaction,
        Dictionary<short, SampleIndexOutput> outputs,
        SampleTimeline timeline,
        CancellationToken cancellationToken)
    {
        foreach (var (identifier, output) in outputs)
        {
            await using var command = new MySqlCommand(
                "UPDATE indexes SET current_value = @current, previous_close_value = @previous, current_value_at_utc = @at, divisor = @divisor WHERE identifier = @identifier",
                connection,
                transaction);
            command.Parameters.AddWithValue("@current", output.CurrentValue);
            command.Parameters.AddWithValue("@previous", output.PreviousCloseValue);
            command.Parameters.AddWithValue("@at", timeline.NowHour);
            command.Parameters.AddWithValue("@divisor", SampleIndexSeries.Divisor);
            command.Parameters.AddWithValue("@identifier", identifier);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private sealed record CatalogueItem(
        int Identifier,
        string SourceKey,
        string Slug,
        short ItemClassIdentifier,
        int? DefaultVariantIdentifier,
        string ClassKey = "");

    private sealed record CatalogueIndex(short Identifier, string Slug, decimal BaseValue);

    private sealed record CatalogueVariant(int Identifier, int ItemIdentifier, string? MarketHashName, string Slug);

    private sealed record CatalogueSnapshot(short GameIdentifier, List<CatalogueItem> Items, List<CatalogueVariant> Variants);

    private sealed record MarketplaceDraw(
        short MarketplaceIdentifier,
        double Presence,
        double Noise,
        int Quantity,
        int Sales,
        double BuyOrder,
        int MinutesSinceChange);

    private sealed record ReferenceEntry(ReferencePrice Row, decimal? Earlier24Hours, decimal? Earlier7Days, decimal? Earlier30Days);
}
