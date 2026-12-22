namespace VirtualEconomyIndex.Data.Queries.Home;

/// <summary>One gainer or loser of the window <c>24-hours</c>. <paramref name="Price"/> is a reference price (no marketplace). Only a served variant page may be linked.</summary>
public sealed record HomePageMoverReadModel(
    int Position,
    string GameSlug,
    string ItemName,
    string ItemSlug,
    string VariantLabel,
    string VariantSlug,
    PriceReadModel Price,
    decimal ChangePercent,
    bool IsVariantPageServed,
    string? ImageSourceUrl);
