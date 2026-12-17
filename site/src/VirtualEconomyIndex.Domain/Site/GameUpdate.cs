namespace VirtualEconomyIndex.Domain.Site;

public sealed class GameUpdate
{
    public int Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public short GameIdentifier { get; set; }
    public GameUpdateType UpdateType { get; set; }
    public GameUpdateSourceName SourceName { get; set; }
    public string SourceKey { get; set; } = string.Empty;
    public string? SourceUrl { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public DateTime PublishedAtUtc { get; set; }
    public DateTime? EndsAtUtc { get; set; }
    public DateTime DetectedAtUtc { get; set; }
    public DateTime? EventModeStartedAtUtc { get; set; }
    public DateTime? EventModeEndedAtUtc { get; set; }
    public int? ContentPageIdentifier { get; set; }
    public GameUpdateStatus Status { get; set; }
    public decimal? IndexValueBefore { get; set; }
    public List<GameUpdateEntity> Entities { get; set; } = [];
    public ContentPage? ContentPage { get; set; }
}
