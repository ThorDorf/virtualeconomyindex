#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>A listed item as the first statement of <see cref="ItemPriceListQuery"/> returns it.</summary>
internal sealed class ItemPriceListItemRow
{
    public int VariantIdentifier { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? ImageSourceUrl { get; set; }

    public string? UrlPath { get; set; }

    public decimal? DailyVolume { get; set; }

    public decimal? DailyValue { get; set; }

    public decimal? TotalDailyValue { get; set; }

    public int TotalItemCount { get; set; }
}
