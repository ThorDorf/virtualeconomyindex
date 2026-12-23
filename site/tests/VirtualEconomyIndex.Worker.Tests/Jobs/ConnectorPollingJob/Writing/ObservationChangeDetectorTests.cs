using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Writing;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ConnectorPollingJob.Writing;

/// <summary>One test per lettered rule of ING-017 step 3 (c to g) and step 4.</summary>
public sealed class ObservationChangeDetectorTests
{
    private const short MarketplaceIdentifier = 7;
    private const decimal Factor = 10m;
    private static readonly DateTime PollStartedAtUtc = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime ObservedAtUtc = new(2027, 1, 1, 12, 0, 3, DateTimeKind.Utc);

    private static readonly Dictionary<int, ListingSummaryState> NoSummaries = [];
    private static readonly Dictionary<string, decimal> NoRates = [];
    private static readonly Dictionary<int, decimal> NoReferencePrices = [];

    // Rule c.
    [Fact]
    public void EuroPriceIsDividedByTheUnitsPerDollar()
    {
        var rates = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase) { ["EUR"] = 0.8m };
        var observation = Observation("A", 8m, 3, currencyCode: "EUR") with { MedianPrice = 4m, HighestBuyOrderPrice = 2m };

        var detection = Detect(Batch((1, observation)), NoSummaries, rates, NoReferencePrices);

        var row = Assert.Single(detection.ObservationRows);
        Assert.Equal(10m, row.Price);
        var summary = Assert.Single(Assert.Single(detection.SummaryGroups).Rows);
        Assert.Equal(10m, summary.LowestPrice);
        Assert.Equal(5m, summary.MedianPrice);
        Assert.Equal(2.5m, summary.HighestBuyOrderPrice);
    }

    [Fact]
    public void PriceInACurrencyWithoutRateIsDroppedAndCountedAsUnconvertible()
    {
        var detection = Detect(Batch((1, Observation("A", 8m, 3, currencyCode: "GBP"))), NoSummaries, NoRates, NoReferencePrices);

        Assert.Empty(detection.ObservationRows);
        Assert.Empty(detection.SummaryGroups);
        Assert.Equal(new PollWriteResult(1, 0, 0, 1, 0), detection.Result);
    }

    [Fact]
    public void RowWithoutAnyPriceNeedsNoRate()
    {
        var detection = Detect(Batch((1, Observation("A", null, 0, currencyCode: "GBP"))), NoSummaries, NoRates, NoReferencePrices);

        var row = Assert.Single(detection.ObservationRows);
        Assert.Null(row.Price);
        Assert.Equal(0, detection.Result.Unconvertible);
    }

    // Rule d.
    [Fact]
    public void PriceElevenTimesTheReferencePriceIsRejected()
    {
        var summaries = new Dictionary<int, ListingSummaryState> { [1] = new(10m, 4) };
        var references = new Dictionary<int, decimal> { [1] = 10m };

        var detection = Detect(Batch((1, Observation("A", 110m, 4))), summaries, NoRates, references);

        Assert.Empty(detection.ObservationRows);
        Assert.Empty(detection.SummaryGroups);
        Assert.Equal(1, detection.Result.Rejected);
        var rejected = Assert.Single(detection.RejectedObservations);
        Assert.Equal(new RejectedObservation("A", 110m, 10m), rejected);
    }

    [Fact]
    public void PriceBelowTheReferencePriceDividedByTheFactorIsRejected()
    {
        var references = new Dictionary<int, decimal> { [1] = 10m };

        var detection = Detect(Batch((1, Observation("A", 0.99m, 4))), NoSummaries, NoRates, references);

        Assert.Equal(1, detection.Result.Rejected);
        Assert.Empty(detection.ObservationRows);
    }

    [Theory]
    [InlineData("100")]
    [InlineData("1")]
    public void PriceExactlyTheFactorAwayIsAccepted(string price)
    {
        var references = new Dictionary<int, decimal> { [1] = 10m };

        var detection = Detect(Batch((1, Observation("A", decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture), 4))), NoSummaries, NoRates, references);

        Assert.Equal(0, detection.Result.Rejected);
        Assert.Single(detection.ObservationRows);
    }

    [Fact]
    public void NoReferencePriceAcceptsEveryPrice()
    {
        var detection = Detect(
            Batch((1, Observation("A", 1_000_000m, 1)), (2, Observation("B", 0.0001m, 1))),
            NoSummaries,
            NoRates,
            new Dictionary<int, decimal> { [3] = 10m });

        Assert.Equal(0, detection.Result.Rejected);
        Assert.Equal(2, detection.ObservationRows.Count);
    }

    [Fact]
    public void RejectionComparesTheConvertedPrice()
    {
        var rates = new Dictionary<string, decimal> { ["DKK"] = 10m };
        var references = new Dictionary<int, decimal> { [1] = 10m };

        // 500 kroner are 50 dollars: five times the reference price, accepted.
        var detection = Detect(Batch((1, Observation("A", 500m, 1, currencyCode: "DKK"))), NoSummaries, rates, references);

        Assert.Equal(0, detection.Result.Rejected);
        Assert.Equal(50m, Assert.Single(detection.ObservationRows).Price);
    }

    // Rule e.
    [Fact]
    public void VariantWithoutSummaryIsChanged()
    {
        var detection = Detect(Batch((1, Observation("A", 5m, 2))), NoSummaries, NoRates, NoReferencePrices);

        Assert.Equal(1, detection.Result.Changed);
        Assert.True(Assert.Single(Assert.Single(detection.SummaryGroups).Rows).HasChanged);
    }

    [Fact]
    public void SamePriceAndQuantityIsUnchanged()
    {
        var summaries = new Dictionary<int, ListingSummaryState> { [1] = new(5.10m, 2) };

        var detection = Detect(Batch((1, Observation("A", 5.1m, 2))), summaries, NoRates, NoReferencePrices);

        Assert.Empty(detection.ObservationRows);
        Assert.Equal(0, detection.Result.Changed);
        Assert.False(Assert.Single(Assert.Single(detection.SummaryGroups).Rows).HasChanged);
    }

    [Fact]
    public void DifferentQuantityIsChanged()
    {
        var summaries = new Dictionary<int, ListingSummaryState> { [1] = new(5m, 2) };

        var detection = Detect(Batch((1, Observation("A", 5m, 3))), summaries, NoRates, NoReferencePrices);

        var row = Assert.Single(detection.ObservationRows);
        Assert.Equal(3, row.Quantity);
        Assert.Equal(1, detection.Result.Changed);
    }

    [Fact]
    public void DifferentPriceIsChanged()
    {
        var summaries = new Dictionary<int, ListingSummaryState> { [1] = new(5m, 2) };

        var detection = Detect(Batch((1, Observation("A", 5.01m, 2))), summaries, NoRates, NoReferencePrices);

        Assert.Equal(5.01m, Assert.Single(detection.ObservationRows).Price);
    }

    // Step 4.
    [Fact]
    public void PricesAreRoundedToFourDecimalsBeforeComparison()
    {
        var summaries = new Dictionary<int, ListingSummaryState> { [1] = new(5.1235m, 2) };

        var detection = Detect(Batch((1, Observation("A", 5.12345m, 2))), summaries, NoRates, NoReferencePrices);

        Assert.Empty(detection.ObservationRows);
        Assert.Equal(5.1235m, Assert.Single(Assert.Single(detection.SummaryGroups).Rows).LowestPrice);
    }

    // Rule f.
    [Fact]
    public void ObservedTimeIsCutToWholeSeconds()
    {
        var observation = Observation("A", 5m, 2) with { ObservedAtUtc = ObservedAtUtc.AddMilliseconds(987) };

        var detection = Detect(Batch((1, observation)), NoSummaries, NoRates, NoReferencePrices);

        Assert.Equal(ObservedAtUtc, Assert.Single(detection.ObservationRows).ObservedAtUtc);
        Assert.Equal(ObservedAtUtc, Assert.Single(detection.SummaryGroups).SeenAtUtc);
    }

    [Fact]
    public void EveryAcceptedRowGoesToTheSummaryAndOnlyChangedRowsToObservations()
    {
        var summaries = new Dictionary<int, ListingSummaryState> { [1] = new(5m, 2), [2] = new(6m, 1) };

        var detection = Detect(
            Batch((1, Observation("A", 5m, 2)), (2, Observation("B", 7m, 1)), (3, Observation("C", 8m, 1))),
            summaries,
            NoRates,
            NoReferencePrices);

        Assert.Equal([2, 3], detection.ObservationRows.Select(row => row.VariantIdentifier));
        var rows = Assert.Single(detection.SummaryGroups).Rows;
        Assert.Equal([(1, false), (2, true), (3, true)], rows.Select(row => (row.VariantIdentifier, row.HasChanged)));
        Assert.All(detection.ObservationRows, row => Assert.Equal(MarketplaceIdentifier, row.MarketplaceIdentifier));
    }

    [Fact]
    public void SummaryRowsAreGroupedBySeenTimeOldestFirst()
    {
        var later = ObservedAtUtc.AddSeconds(20);
        var detection = Detect(
            Batch((1, Observation("A", 5m, 2) with { ObservedAtUtc = later }), (2, Observation("B", 6m, 2)), (3, Observation("C", 7m, 2) with { ObservedAtUtc = later })),
            NoSummaries,
            NoRates,
            NoReferencePrices);

        Assert.Equal([ObservedAtUtc, later], detection.SummaryGroups.Select(group => group.SeenAtUtc));
        Assert.Equal([1, 3], detection.SummaryGroups[1].Rows.Select(row => row.VariantIdentifier));
    }

    [Fact]
    public void VariantSeenTwiceKeepsTheLastValuesAndStaysChanged()
    {
        var summaries = new Dictionary<int, ListingSummaryState> { [1] = new(5m, 2) };

        var detection = Detect(
            Batch((1, Observation("A", 6m, 2)), (1, Observation("A", 6m, 2) with { ListingUrl = "https://example.test/a" })),
            summaries,
            NoRates,
            NoReferencePrices);

        Assert.Single(detection.ObservationRows);
        var row = Assert.Single(Assert.Single(detection.SummaryGroups).Rows);
        Assert.True(row.HasChanged);
        Assert.Equal("https://example.test/a", row.ListingUrl);
    }

    // Rule g.
    [Fact]
    public void CompleteSnapshotDelistsListedVariantsAbsentFromThePoll()
    {
        var summaries = new Dictionary<int, ListingSummaryState>
        {
            [1] = new(5m, 2),
            [2] = new(6m, 1),
            [3] = new(null, 0),
            [4] = new(null, 3),
        };

        var detection = Detect(Batch(isCompleteSnapshot: true, (1, Observation("A", 5m, 2))), summaries, NoRates, NoReferencePrices);

        Assert.Equal(2, detection.Result.Delisted);
        Assert.Equal([2, 4], detection.ObservationRows.Select(row => row.VariantIdentifier));
        Assert.All(detection.ObservationRows, row =>
        {
            Assert.Null(row.Price);
            Assert.Equal(0, row.Quantity);
            Assert.Equal(PollStartedAtUtc, row.ObservedAtUtc);
        });
        var delistedSummaries = detection.SummaryGroups.Single(group => group.SeenAtUtc == PollStartedAtUtc).Rows;
        Assert.All(delistedSummaries, row =>
        {
            Assert.True(row.HasChanged);
            Assert.Null(row.LowestPrice);
            Assert.Equal(0, row.Quantity);
        });
    }

    [Fact]
    public void IncompletePollDelistsNothing()
    {
        var summaries = new Dictionary<int, ListingSummaryState> { [2] = new(6m, 1) };

        var detection = Detect(Batch((1, Observation("A", 5m, 2))), summaries, NoRates, NoReferencePrices);

        Assert.Equal(0, detection.Result.Delisted);
        Assert.DoesNotContain(detection.ObservationRows, row => row.VariantIdentifier == 2);
    }

    [Fact]
    public void RejectedOrUnconvertibleVariantIsNotDelisted()
    {
        var summaries = new Dictionary<int, ListingSummaryState> { [1] = new(5m, 2), [2] = new(6m, 1) };
        var references = new Dictionary<int, decimal> { [1] = 5m };

        var detection = Detect(
            Batch(isCompleteSnapshot: true, (1, Observation("A", 500m, 2)), (2, Observation("B", 6m, 1, currencyCode: "GBP"))),
            summaries,
            NoRates,
            references);

        Assert.Equal(new PollWriteResult(2, 0, 1, 1, 0), detection.Result);
        Assert.Empty(detection.ObservationRows);
    }

    [Fact]
    public void ObservationOfAnUnknownKindIsTreatedAsUtc()
    {
        var unspecified = new DateTime(2027, 1, 1, 12, 0, 3, 500, DateTimeKind.Unspecified);

        var cut = ObservationChangeDetector.ToWholeSeconds(unspecified);

        Assert.Equal(DateTimeKind.Utc, cut.Kind);
        Assert.Equal(ObservedAtUtc, cut);
    }

    [Fact]
    public void ASourceThatNeedsAReferencePriceShowsNoPriceWithoutOneAndLosesTheStoredOne()
    {
        var summaries = new Dictionary<int, ListingSummaryState> { [1] = new(10m, 4), [3] = new(10m, 4), [4] = new(10m, 4) };
        var references = new Dictionary<int, decimal> { [3] = 10m, [4] = 10m };
        var batch = Batch(
            (1, Observation("Stored", 10m, 4) with { HighestBuyOrderPrice = 9m }),
            (2, Observation("New", 10m, 4)),
            (3, Observation("Rejected", 1000m, 4)),
            (4, Observation("Accepted", 11m, 4) with { HighestBuyOrderPrice = 9m }),
            (5, Observation("Only a buy order", null, 0) with { HighestBuyOrderPrice = 900m })) with
        { RequiresReferencePrice = true };

        var detection = Detect(batch, summaries, NoRates, references);

        var rows = detection.SummaryGroups.SelectMany(group => group.Rows).ToDictionary(row => row.VariantIdentifier);
        Assert.Equal([1, 3, 4], rows.Keys.Order());
        Assert.All([rows[1], rows[3]], row => Assert.Equal((null, 0, null, true), (row.LowestPrice, row.Quantity, row.HighestBuyOrderPrice, row.HasChanged)));
        Assert.Equal((11m, 9m), (rows[4].LowestPrice, rows[4].HighestBuyOrderPrice));
        Assert.Equal(new PollWriteResult(5, 3, 1, 0, 0, Withheld: 2), detection.Result);
    }

    private static ObservationChangeDetection Detect(
        PollBatch batch,
        IReadOnlyDictionary<int, ListingSummaryState> summaries,
        IReadOnlyDictionary<string, decimal> rates,
        IReadOnlyDictionary<int, decimal> references) =>
        ObservationChangeDetector.Detect(batch, summaries, rates, references, Factor);

    private static PollBatch Batch(params (int VariantIdentifier, MarketplaceObservation Observation)[] observations) =>
        Batch(false, observations);

    private static PollBatch Batch(bool isCompleteSnapshot, params (int VariantIdentifier, MarketplaceObservation Observation)[] observations) =>
        new(
            MarketplaceIdentifier,
            GameIdentifier: 1,
            "Test",
            observations.Select(pair => new MatchedObservation(pair.VariantIdentifier, pair.Observation)).ToList(),
            isCompleteSnapshot,
            PollStartedAtUtc);

    private static MarketplaceObservation Observation(string marketHashName, decimal? price, int? quantity, string currencyCode = "USD") =>
        new(marketHashName, null, price, currencyCode, quantity, null, null, null, null, ObservedAtUtc, null);
}
