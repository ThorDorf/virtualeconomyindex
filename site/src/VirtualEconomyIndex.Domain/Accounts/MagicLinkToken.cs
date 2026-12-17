namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>One row of the <c>magic_link_tokens</c> table (data model section 2.5 or 2.6).</summary>
public sealed class MagicLinkToken
{
    public long Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public string Email { get; set; } = string.Empty;

    public long? UserIdentifier { get; set; }

    public string TokenHash { get; set; } = string.Empty;

    public DateTime ExpiresAtUtc { get; set; }

    public DateTime? ConsumedAtUtc { get; set; }
}
