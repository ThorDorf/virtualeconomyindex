#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>The bucket size of a price history: one point per hour or one point per day (Coordinated Universal Time).</summary>
public enum PriceHistoryGranularity
{
    Hourly,
    Daily,
}
