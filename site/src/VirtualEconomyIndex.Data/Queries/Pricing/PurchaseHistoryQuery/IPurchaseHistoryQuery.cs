#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>The days a variant can be "bought" on in the tool "What if you had bought it?" (task TLS-021).</summary>
public interface IPurchaseHistoryQuery
{
    /// <summary>
    /// Returns the days from <paramref name="fromDate"/> that have a closing reference price above zero, oldest first. Unlike
    /// <see cref="IPriceHistoryQuery"/> it fills no gaps and says which days are reconstructed. Empty for an unknown variant.
    /// </summary>
    Task<IReadOnlyList<PurchaseHistoryDayReadModel>> GetAsync(short gameIdentifier, int variantIdentifier, DateOnly fromDate, CancellationToken cancellationToken);
}
