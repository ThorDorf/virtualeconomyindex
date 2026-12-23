namespace VirtualEconomyIndex.Data.AccountServices.InventoryRequests;

/// <summary>One line of an inventory with the item and price behind its market name; without a match only the name is known.</summary>
public sealed record InventoryHoldingReadModel(string MarketHashName, int Quantity)
{
    public string? ItemSlug { get; init; }

    public string? CategoryName { get; init; }

    public string? ImageSourceUrl { get; init; }

    public string? RarityName { get; init; }

    public decimal? ReferencePrice { get; init; }

    public decimal? ChangePercent24Hours { get; init; }

    public decimal? ChangePercent7Days { get; init; }

    public DateTime? PriceCalculatedAtUtc { get; init; }
}
