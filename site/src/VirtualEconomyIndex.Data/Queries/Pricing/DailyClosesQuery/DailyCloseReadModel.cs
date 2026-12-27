#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <param name="VariantIdentifier">The variant.</param>
/// <param name="Date">The day.</param>
/// <param name="Price">The closing reference price of that day.</param>
public sealed record DailyCloseReadModel(int VariantIdentifier, DateOnly Date, decimal Price);
