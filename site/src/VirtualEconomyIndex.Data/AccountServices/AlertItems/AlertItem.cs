namespace VirtualEconomyIndex.Data.AccountServices.AlertItems;

/// <summary>One version of an item as alerts need it: its name, page and current prices in the currency of its game.</summary>
public sealed class AlertItem
{
    public int VariantIdentifier { get; init; }

    public string GameSlug { get; init; } = string.Empty;

    public string ItemName { get; init; } = string.Empty;

    public string ItemSlug { get; init; } = string.Empty;

    public string VariantLabel { get; init; } = string.Empty;

    public string VariantSlug { get; init; } = string.Empty;

    public string? MarketHashName { get; init; }

    public string? ImageSourceUrl { get; init; }

    public bool IsDefaultVariant { get; init; }

    public bool HasOtherVariants { get; init; }

    public bool IsContainer { get; init; }

    public string CurrencyCode { get; init; } = string.Empty;

    public decimal? ReferencePrice { get; init; }

    public DateTime? ReferencePriceAtUtc { get; init; }

    public decimal? LowestAsk { get; init; }

    public decimal? ChangePercent24Hours { get; init; }

    public decimal? ChangePercent7Days { get; init; }

    /// <summary>The name with its version: the market name when there is one, otherwise the item name and the label.</summary>
    public string DisplayName => MarketHashName is { Length: > 0 } marketName
        ? marketName
        : HasOtherVariants && VariantLabel.Length > 0 ? $"{ItemName} ({VariantLabel})" : ItemName;

    /// <summary>The path of the page that shows this version.</summary>
    public string Path => IsContainer
        ? $"/{GameSlug}/cases/{ItemSlug}/"
        : IsDefaultVariant ? $"/{GameSlug}/items/{ItemSlug}/" : $"/{GameSlug}/items/{ItemSlug}/{VariantSlug}/";
}
