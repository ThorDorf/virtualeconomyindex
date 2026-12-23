#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Indexes;

/// <summary>One current constituent. <paramref name="ReferencePrice"/> and <paramref name="ChangePercent24Hours"/> are <c>null</c> without a reference price.</summary>
public sealed record IndexPageConstituentReadModel(
    int Position,
    int VariantIdentifier,
    string ItemName,
    string ItemSlug,
    string VariantLabel,
    string VariantSlug,
    decimal Weight,
    PriceReadModel? ReferencePrice,
    decimal? ChangePercent24Hours)
{
    /// <summary>The served page of the item: the case page for a case, otherwise the item page. Null when neither is served, so nothing may link to it.</summary>
    public string? PagePath { get; init; }

    /// <summary>The catalogue's image key of the item, or null without a picture.</summary>
    public string? ImageSourceUrl { get; init; }
}
