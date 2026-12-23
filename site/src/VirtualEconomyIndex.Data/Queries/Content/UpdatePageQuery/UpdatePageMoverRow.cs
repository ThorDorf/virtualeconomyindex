#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Content;

/// <summary>One row of the combined movers statement. <see cref="IsGainer"/> says which of the two lists the row belongs to.</summary>
internal sealed class UpdatePageMoverRow
{
    public bool IsGainer { get; init; }

    public int VariantIdentifier { get; init; }

    public string ItemName { get; init; } = string.Empty;

    public string ItemSlug { get; init; } = string.Empty;

    public string VariantLabel { get; init; } = string.Empty;

    public string VariantSlug { get; init; } = string.Empty;

    public decimal ClosePrice { get; init; }

    public decimal CurrentPrice { get; init; }

    public DateTime CalculatedAtUtc { get; init; }

    /// <summary>The path of the page, or null when it is not served.</summary>
    public string? UrlPath { get; init; }

    /// <summary>The source address of the item's picture, or null.</summary>
    public string? ImageSourceUrl { get; init; }
}
