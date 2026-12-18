namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>
/// A container of the sample catalogue. Items are named by their display name. <paramref name="KeyName"/> is
/// <see langword="null"/> for a container that opens without a key.
/// </summary>
internal sealed record SampleContainer(
    string Name,
    string? KeyName,
    IReadOnlyList<string> ContentNames,
    string? CollectionSourceKey);
