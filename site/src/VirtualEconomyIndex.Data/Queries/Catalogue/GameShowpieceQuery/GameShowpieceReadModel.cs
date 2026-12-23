namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// The item that stands for a game: a famous one named in the configuration, otherwise the dearest. The price is in
/// <see cref="CurrencyCode"/>; <see cref="Closes"/> are its daily closes, oldest first.
/// </summary>
public sealed record GameShowpieceReadModel(
    string GameSlug,
    string ItemName,
    string ItemSlug,
    string? ImageSourceUrl,
    bool IsItemPageServed,
    decimal Price,
    string CurrencyCode,
    DateTime CalculatedAtUtc,
    IReadOnlyList<SparklinePointReadModel> Closes);
