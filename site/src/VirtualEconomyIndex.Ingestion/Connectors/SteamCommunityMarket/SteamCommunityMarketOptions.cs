using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Ingestion.Connectors.SteamCommunityMarket;

/// <summary>The keys of <c>Connectors:SteamCommunityMarket</c> that only this connector reads.</summary>
public sealed class SteamCommunityMarketOptions
{
    public const string SectionName = "Connectors:SteamCommunityMarket";

    /// <summary>Results requested per page (the <c>count</c> parameter).</summary>
    [Range(1, int.MaxValue)]
    public int PageSize { get; set; } = 100;

    /// <summary>
    /// How long the connector stays quiet after HTTP 429. The pause itself is applied by the shared handler from
    /// <c>Backoff:InitialPauseSeconds</c>; both keys carry the same value in the fragment.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int ResumeAfterTooManyRequestsSeconds { get; set; } = 1800;
}
