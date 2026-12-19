namespace VirtualEconomyIndex.Worker.Jobs.MarketplaceConfigurationSyncJob;

/// <summary>One <c>Indexes:Definitions:&lt;IndexSlug&gt;</c> section.</summary>
/// <param name="ConfigurationKey">The key, which is also the slug.</param>
/// <param name="Name">The display name.</param>
/// <param name="GameSlug">Null for a composite index.</param>
/// <param name="IsDirectValue">True when <c>Weighting</c> is <c>DirectValue</c>.</param>
/// <param name="BaseValue">The base value, 1000 when absent.</param>
/// <param name="BaseDate">Null when <c>BaseDateUtc</c> is empty.</param>
internal sealed record IndexDefinition(
    string ConfigurationKey,
    string Name,
    string? GameSlug,
    bool IsDirectValue,
    decimal BaseValue,
    DateOnly? BaseDate);
