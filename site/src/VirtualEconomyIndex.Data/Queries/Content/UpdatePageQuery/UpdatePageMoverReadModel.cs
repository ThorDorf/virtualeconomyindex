#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Content;

/// <summary>A variant that moved since the update: the daily close on the update's date against the current reference price.</summary>
public sealed record UpdatePageMoverReadModel(
    int VariantIdentifier,
    string ItemName,
    string ItemSlug,
    string VariantLabel,
    string VariantSlug,
    decimal PriceOnUpdateDate,
    PriceReadModel CurrentReferencePrice,
    decimal ChangePercent);
