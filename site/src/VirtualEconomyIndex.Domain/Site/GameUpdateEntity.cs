namespace VirtualEconomyIndex.Domain.Site;

public sealed class GameUpdateEntity
{
    public int GameUpdateIdentifier { get; set; }
    public GameUpdateEntityType EntityType { get; set; }
    public int EntityIdentifier { get; set; }
    public decimal? FirstObservedPrice { get; set; }
    public DateTime? FirstObservedAtUtc { get; set; }
}
