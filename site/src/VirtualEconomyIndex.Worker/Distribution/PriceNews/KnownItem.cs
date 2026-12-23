namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>An item every player of its game knows, with its price now.</summary>
public sealed record KnownItem(string GameSlug, string CurrencyCode, int VariantIdentifier, string Name, string PagePath, decimal Price, string? ImageSourceUrl);

/// <summary>Reads the items named in <c>Distribution:PriceNews:Games:&lt;slug&gt;:KnownItems</c>.</summary>
public interface IKnownItemReader
{
    /// <summary>Those of a released game that have a page and a price calculated since then, in the order of their names.</summary>
    Task<IReadOnlyList<KnownItem>> ReadAsync(string gameSlug, IReadOnlyCollection<string> names, DateTime calculatedSinceUtc, CancellationToken cancellationToken);
}
