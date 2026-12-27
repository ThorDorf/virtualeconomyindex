namespace VirtualEconomyIndex.Api.Endpoints.PriceFiles;

/// <summary>A finished file: the whole answer, compressed with gzip.</summary>
public sealed record PriceFile(string Path, DateTime MadeAtUtc);
