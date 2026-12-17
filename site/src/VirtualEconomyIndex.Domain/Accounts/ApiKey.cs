namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>One row of the <c>api_keys</c> table (data model section 2.5 or 2.6).</summary>
public sealed class ApiKey
{
    public long Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public long UserIdentifier { get; set; }

    public string Name { get; set; } = string.Empty;

    public string KeyPrefix { get; set; } = string.Empty;

    public string KeyHash { get; set; } = string.Empty;

    public string TierName { get; set; } = string.Empty;

    public DateOnly? LastUsedOn { get; set; }

    public DateTime? RevokedAtUtc { get; set; }
}
