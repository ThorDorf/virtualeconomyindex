namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>A collection of the sample catalogue; its items are the contents of the container named <paramref name="ContainerName"/>.</summary>
internal sealed record SampleCollection(string SourceKey, string Name, string ContainerName, DateOnly ReleasedOn);
