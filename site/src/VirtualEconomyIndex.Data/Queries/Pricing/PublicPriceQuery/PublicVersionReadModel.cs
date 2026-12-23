#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>
/// A version of an item, such as "StatTrak Field-Tested". It has no change in percent: the price it is measured from can be
/// an imported one, which the change and the price together would give away (decision DATA-5).
/// </summary>
/// <param name="VariantIdentifier">The variant.</param>
/// <param name="Slug">Its name in addresses.</param>
/// <param name="Label">Its name.</param>
/// <param name="Price">The reference price in United States dollars, or null when there is none that may be passed on.</param>
/// <param name="IsPriceCurrent">False when no marketplace has shown an offer for so long that <paramref name="Price"/> is only the last known one.</param>
/// <param name="CalculatedAtUtc">When the price was calculated, or null without a price.</param>
/// <param name="MarketplaceCount">How many marketplaces the price is calculated from; 0 without a price.</param>
public sealed record PublicVersionReadModel(
    int VariantIdentifier,
    string Slug,
    string Label,
    decimal? Price,
    bool IsPriceCurrent,
    DateTime? CalculatedAtUtc,
    int MarketplaceCount);
