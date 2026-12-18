namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>An item or container of the newest lists. <c>released_on</c> is read as numbers: the provider cannot project a <c>DATE</c> into <see cref="DateOnly"/>.</summary>
internal sealed class GameHubItemRow
{
    public int Identifier { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Slug { get; init; } = string.Empty;

    public string? ImageFileName { get; init; }

    public string? ImageSourceUrl { get; init; }

    public int? ReleasedOnYear { get; init; }

    public int? ReleasedOnMonth { get; init; }

    public int? ReleasedOnDay { get; init; }

    public string? RarityName { get; init; }

    public string? RarityColourHex { get; init; }

    public string? ContainerType { get; init; }

    public decimal? ReferencePrice { get; init; }

    public DateTime? ReferenceCalculatedAtUtc { get; init; }

    public decimal? ReturnRatio { get; init; }

    public DateOnly? ReleasedOn =>
        this is { ReleasedOnYear: { } year, ReleasedOnMonth: { } month, ReleasedOnDay: { } day } ? new DateOnly(year, month, day) : null;
}
