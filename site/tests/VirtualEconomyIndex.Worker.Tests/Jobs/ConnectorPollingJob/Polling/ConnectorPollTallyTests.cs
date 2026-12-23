using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Matching;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ConnectorPollingJob.Polling;

/// <summary>Validation, matching and counting of the observations of one poll.</summary>
public sealed class ConnectorPollTallyTests
{
    private const string KnownName = "AK-47 | Redline (Field-Tested)";
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly VariantMatchIndex Index = new([KeyValuePair.Create(KnownName, 7)], [KeyValuePair.Create("external-8", 8)]);

    [Fact]
    public void An_invalid_observation_is_dropped_and_counted()
    {
        var tally = new ConnectorPollTally(Index, 20);

        tally.Add(Observation(KnownName, -1m));
        tally.Add(Observation(KnownName, 5m) with { CurrencyCode = "usd" });
        tally.Add(Observation(KnownName, 5m));

        Assert.Equal(3, tally.FetchedCount);
        Assert.Equal(2, tally.InvalidCount);
        Assert.Equal("LowestPrice is negative or above the maximum.", tally.FirstInvalidReason);
        var matched = Assert.Single(tally.Matched);
        Assert.Equal(7, matched.VariantIdentifier);
        Assert.Equal(0, tally.Unmatched.Count);
    }

    [Fact]
    public void Names_and_external_identifiers_are_matched_and_unmatched_names_counted_once()
    {
        var tally = new ConnectorPollTally(Index, 20);

        tally.Add(Observation("Unknown", 1m) with { ExternalItemIdentifier = "external-8" });
        tally.Add(Observation("Missing", 1m));
        tally.Add(Observation("Missing", 2m));

        Assert.Equal(8, Assert.Single(tally.Matched).VariantIdentifier);
        Assert.Equal(1, tally.Unmatched.Count);
        Assert.Equal(["Missing"], tally.Unmatched.Sample);
    }

    [Fact]
    public void The_last_non_null_resume_cursor_is_kept()
    {
        var tally = new ConnectorPollTally(Index, 20);

        tally.Add(Observation(KnownName, 1m) with { NextResumeCursor = "first" });
        tally.Add(Observation(KnownName, 1m) with { NextResumeCursor = "second" });
        tally.Add(Observation(KnownName, 1m));

        Assert.Equal("second", tally.LastResumeCursor);
    }

    [Fact]
    public void An_offer_above_the_maximum_price_is_left_out()
    {
        var tally = new ConnectorPollTally(Index, 20, maximumPrice: 5000m);

        tally.Add(Observation(KnownName, 700_000m));
        tally.Add(Observation(KnownName, 5000m));

        Assert.Equal(5000m, Assert.Single(tally.Matched).Observation.LowestPrice);
        Assert.Equal((2, 0), (tally.FetchedCount, tally.InvalidCount));
    }

    private static MarketplaceObservation Observation(string name, decimal price)
    {
        return new MarketplaceObservation(name, null, price, "USD", 1, null, null, null, null, Now, null);
    }
}
