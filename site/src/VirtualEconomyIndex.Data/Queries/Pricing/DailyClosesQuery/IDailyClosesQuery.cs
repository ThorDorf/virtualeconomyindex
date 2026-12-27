#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>The daily closing prices of some variants.</summary>
public interface IDailyClosesQuery
{
    /// <summary>The closes from <paramref name="firstDate"/> to <paramref name="lastDate"/>, by variant and then oldest first. A day without a price is left out.</summary>
    Task<IReadOnlyList<DailyCloseReadModel>> GetAsync(IReadOnlyCollection<int> variantIdentifiers, DateOnly firstDate, DateOnly lastDate, CancellationToken cancellationToken);
}
