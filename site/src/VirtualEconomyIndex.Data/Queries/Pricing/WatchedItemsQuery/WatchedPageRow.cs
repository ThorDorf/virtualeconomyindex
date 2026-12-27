#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>The item behind a watched page, as the first two statements of <see cref="WatchedItemsQuery"/> return it.</summary>
internal sealed class WatchedPageRow
{
    public string PagePath { get; set; } = string.Empty;

    public string GameSlug { get; set; } = string.Empty;

    public string GameName { get; set; } = string.Empty;

    public short? NativeCurrencyIdentifier { get; set; }

    public int ItemIdentifier { get; set; }

    public int? DefaultVariantIdentifier { get; set; }

    public string ItemName { get; set; } = string.Empty;

    public string? ImageSourceUrl { get; set; }
}
