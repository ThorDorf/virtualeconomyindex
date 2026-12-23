namespace VirtualEconomyIndex.Api.Endpoints.Items;

public sealed record GameAnswer(string Slug, string Name, string PageAddress);

/// <summary>An item in a list, with the price of the version its page opens with.</summary>
public sealed record ListedItemAnswer(string Slug, string Name, string PageAddress, string? VariantSlug, string? VariantName, ReferencePriceAnswer? ReferencePrice);

public sealed record ItemAnswer(string Slug, string Name, string PageAddress, IReadOnlyList<ItemVariantAnswer> Variants);

public sealed record ItemVariantAnswer(string Slug, string Name, ReferencePriceAnswer? ReferencePrice);

/// <summary>Our reference price in United States dollars, with what it is made of and when.</summary>
public sealed record ReferencePriceAnswer(
    decimal Amount,
    DateTime CalculatedAtUtc,
    bool IsCurrent,
    int MarketplaceCount);

public sealed record ItemHistoryAnswer(string ItemSlug, string VariantSlug, string PageAddress, string From, string To, IReadOnlyList<DailyCloseAnswer> Closes);

public sealed record DailyCloseAnswer(string Date, decimal Close);
