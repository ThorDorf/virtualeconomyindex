namespace VirtualEconomyIndex.Api.Endpoints.PriceFiles;

/// <summary>Our reference price in United States dollars. In the file it stands under the name Steam's market uses.</summary>
public sealed record NamedPriceAnswer(decimal Amount, DateTime CalculatedAtUtc, int MarketplaceCount);
