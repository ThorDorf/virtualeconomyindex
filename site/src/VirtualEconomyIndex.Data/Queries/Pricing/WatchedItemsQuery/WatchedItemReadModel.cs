#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>A watched item with its price now and since it was added. Prices are in <paramref name="CurrencyCode"/> (decision URL-3).</summary>
/// <param name="Path">The address as requested.</param>
/// <param name="AddedOn">The day as requested.</param>
/// <param name="PagePath">The served page of the item or case, without the version.</param>
/// <param name="VersionSlug">The version the address names, or null for the default one.</param>
/// <param name="AliasPath">The other address of the same thing: the default version has its own address and that of the item. Null for any other version.</param>
/// <param name="GameSlug">The game.</param>
/// <param name="ItemIdentifier">The item; for a case the item that is the case.</param>
/// <param name="VariantIdentifier">The version whose price is read, or null when the item has none.</param>
/// <param name="ItemName">The item name.</param>
/// <param name="VersionLabel">The label of the version when the item has more than one, otherwise null.</param>
/// <param name="ImageSourceUrl">The picture key, or null.</param>
/// <param name="CurrencyCode">US dollars, or the own currency of the game.</param>
/// <param name="Price">The reference price, or null while there is none.</param>
/// <param name="IsPriceCurrent">False when no marketplace has shown an offer for so long that <paramref name="Price"/> is only the last known one.</param>
/// <param name="PriceCalculatedAtUtc">When <paramref name="Price"/> was calculated.</param>
/// <param name="ChangePercent24Hours">The change over 24 hours; null when it is unknown or the price is not current.</param>
/// <param name="PriceWhenAdded">The daily close of <paramref name="AddedOn"/>; null on that day itself and when the day has none.</param>
/// <param name="Closes">The daily closes of the last days, oldest first.</param>
public sealed record WatchedItemReadModel(
    string Path,
    DateOnly AddedOn,
    string PagePath,
    string? VersionSlug,
    string? AliasPath,
    string GameSlug,
    int ItemIdentifier,
    int? VariantIdentifier,
    string ItemName,
    string? VersionLabel,
    string? ImageSourceUrl,
    string CurrencyCode,
    decimal? Price,
    bool IsPriceCurrent,
    DateTime? PriceCalculatedAtUtc,
    decimal? ChangePercent24Hours,
    decimal? PriceWhenAdded,
    IReadOnlyList<SparklinePointReadModel> Closes)
{
    /// <summary>The name of the game.</summary>
    public string GameName { get; init; } = string.Empty;

    /// <summary>The change from <see cref="PriceWhenAdded"/> to <see cref="Price"/>, or null when one of them is missing.</summary>
    public decimal? ChangePercentSinceAdded => PriceWhenAdded is > 0m && Price is { } price
        ? (price - PriceWhenAdded.Value) / PriceWhenAdded.Value * 100m
        : null;
}
