namespace VirtualEconomyIndex.Ingestion.Connectors.Waxpeer;

/// <summary>The items of a further game of Waxpeer, from the same keyless list the prices come from.</summary>
public interface IWaxpeerItemClient
{
    /// <summary>Every named item of the game in <c>Connectors:Waxpeer:Games:&lt;game slug&gt;</c>, each name once.</summary>
    Task<IReadOnlyList<WaxpeerItem>> GetItemsAsync(string gameSlug, CancellationToken cancellationToken);
}

/// <summary>One item: its market hash name, Waxpeer's type text and the address of its picture.</summary>
public sealed record WaxpeerItem(string MarketHashName, string? Type, string? ImageUrl, string? Group);
