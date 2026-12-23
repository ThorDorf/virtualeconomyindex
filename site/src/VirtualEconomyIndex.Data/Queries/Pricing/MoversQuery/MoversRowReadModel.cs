#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>One ranked entry. <paramref name="Price"/> is a reference price (no marketplace) observed at the snapshot time; <paramref name="ItemClassKey"/> says what kind of item it is, such as "Knife".</summary>
public sealed record MoversRowReadModel(
    int Position,
    int VariantIdentifier,
    string ItemName,
    string ItemSlug,
    string VariantLabel,
    string VariantSlug,
    string? ImageFileName,
    string? ImageSourceUrl,
    PriceReadModel Price,
    decimal PreviousPrice,
    decimal ChangePercent,
    int? LiquidityScore,
    string? ItemClassKey = null)
{
    /// <summary>The path of the case page when the entry is a case, capsule or package: those have no item page. Null otherwise.</summary>
    public string? ContainerUrlPath { get; init; }
}
