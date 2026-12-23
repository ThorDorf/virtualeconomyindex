using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Matching;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Writing;

namespace VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling;

/// <summary>
/// What one poll has received so far: the matched observations, the counts and the last non-null resume cursor
/// (architecture section 5.2, steps 1 and 3). Observations that fail <see cref="MarketplaceObservationValidator"/> are
/// dropped and counted; an offer above the maximum price of the game is left out as if it were not there.
/// </summary>
internal sealed class ConnectorPollTally(VariantMatchIndex matchIndex, int unmatchedNamesLogged, decimal? maximumPrice = null)
{
    private readonly List<MatchedObservation> matched = [];

    public IReadOnlyList<MatchedObservation> Matched => matched;

    public UnmatchedNameReport Unmatched { get; } = new(unmatchedNamesLogged);

    /// <summary>Every observation the connector returned, valid or not.</summary>
    public int FetchedCount { get; private set; }

    /// <summary>Observations dropped by <see cref="MarketplaceObservationValidator"/>.</summary>
    public int InvalidCount { get; private set; }

    /// <summary>The reason the first invalid observation was dropped.</summary>
    public string? FirstInvalidReason { get; private set; }

    /// <summary>The last non-null <see cref="MarketplaceObservation.NextResumeCursor"/> received.</summary>
    public string? LastResumeCursor { get; private set; }

    public void Add(MarketplaceObservation observation)
    {
        ArgumentNullException.ThrowIfNull(observation);

        FetchedCount++;
        if (observation.NextResumeCursor is not null)
        {
            LastResumeCursor = observation.NextResumeCursor;
        }

        if (!MarketplaceObservationValidator.IsValid(observation, out var reason))
        {
            InvalidCount++;
            FirstInvalidReason ??= reason;
            return;
        }

        if (observation.LowestPrice > maximumPrice)
        {
            return;
        }

        if (matchIndex.TryMatch(observation.MarketHashName, observation.ExternalItemIdentifier, out var variantIdentifier))
        {
            matched.Add(new MatchedObservation(variantIdentifier, observation));
        }
        else
        {
            Unmatched.Add(observation.MarketHashName);
        }
    }
}
