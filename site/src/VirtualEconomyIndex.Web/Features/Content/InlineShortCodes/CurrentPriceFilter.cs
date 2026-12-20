using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

/// <summary>Keeps only a price that is current (specification 2.3): a stale or expired price is never written into prose.</summary>
public sealed class CurrentPriceFilter(IDisplayFormatter formatter, TimeProvider timeProvider)
{
    public PriceReadModel? KeepCurrent(PriceReadModel? price) => price is not null && IsCurrent(price.ObservedAtUtc) ? price : null;

    public bool IsCurrent(DateTime observedAtUtc) =>
        formatter.GetFreshnessLevel(new DateTimeOffset(DateTime.SpecifyKind(observedAtUtc, DateTimeKind.Utc)), timeProvider.GetUtcNow())
        != FreshnessLevel.Stale;
}
